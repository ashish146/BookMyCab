using BookMyCab.Application.Interfaces;
using BookMyCab.Domain.Entities;
using BookMyCab.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace BookMyCab.Application.Services;

public class AccountService(IUnitOfWork uow) : IAccountService
{
    // ── Transactions ────────────────────────────────────────────────────────

    public async Task<IEnumerable<AccountTransaction>> GetAllAsync(
        DateTime? from = null, DateTime? to = null,
        TransactionType? type = null, TransactionSource? source = null,
        int? bankAccountId = null)
    {
        var q = uow.AccountTransactions.Query()
            .AsNoTracking()
            .Include(t => t.Booking).ThenInclude(b => b!.Customer)
            .Include(t => t.RecordedBy)
            .Include(t => t.BankAccount)
            .AsQueryable();

        if (from.HasValue)          q = q.Where(t => t.TransactionDate >= from.Value);
        if (to.HasValue)            q = q.Where(t => t.TransactionDate <= to.Value.AddDays(1));
        if (type.HasValue)          q = q.Where(t => t.Type == type.Value);
        if (source.HasValue)        q = q.Where(t => t.Source == source.Value);
        if (bankAccountId.HasValue) q = q.Where(t => t.BankAccountId == bankAccountId.Value);

        return await q.OrderByDescending(t => t.TransactionDate).ToListAsync();
    }

    public async Task<(decimal Credits, decimal Debits, decimal Balance)> GetSummaryAsync(
        DateTime? from = null, DateTime? to = null, int? bankAccountId = null)
    {
        var q = uow.AccountTransactions.Query().AsNoTracking();
        if (from.HasValue)          q = q.Where(t => t.TransactionDate >= from.Value);
        if (to.HasValue)            q = q.Where(t => t.TransactionDate <= to.Value.AddDays(1));
        if (bankAccountId.HasValue) q = q.Where(t => t.BankAccountId == bankAccountId.Value);

        var credits = await q.Where(t => t.Type == TransactionType.Credit).SumAsync(t => (decimal?)t.Amount) ?? 0;
        var debits  = await q.Where(t => t.Type == TransactionType.Debit).SumAsync(t => (decimal?)t.Amount) ?? 0;
        return (credits, debits, credits - debits);
    }

    public async Task<(bool Success, string Message)> AddManualAsync(
        TransactionType type, TransactionSource source, decimal amount,
        string description, PaymentMethod? paymentMethod, string? referenceNumber,
        string? notes, int recordedByUserId, int? bankAccountId = null,
        DateTime? transactionDate = null)
    {
        if (amount <= 0) return (false, "Amount must be greater than zero.");

        await uow.AccountTransactions.AddAsync(new AccountTransaction
        {
            TransactionNumber = GenerateTxnNumber(),
            Type = type,
            Source = source,
            Amount = amount,
            Description = description,
            PaymentMethod = paymentMethod,
            ReferenceNumber = referenceNumber,
            Notes = notes,
            RecordedByUserId = recordedByUserId,
            BankAccountId = bankAccountId,
            TransactionDate = transactionDate?.ToUniversalTime() ?? DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        });

        await uow.SaveChangesAsync();
        return (true, "Transaction recorded successfully.");
    }

    public async Task<(bool Success, string Message)> PostBookingPaymentAsync(
        int bookingId, int bankAccountId, PaymentMethod method, decimal amount,
        int recordedByUserId, string? referenceNumber = null)
    {
        if (amount <= 0) return (false, "Amount must be positive.");

        await uow.AccountTransactions.AddAsync(new AccountTransaction
        {
            TransactionNumber = GenerateTxnNumber(),
            Type = TransactionType.Credit,
            Source = TransactionSource.Booking,
            Amount = amount,
            Description = "Booking payment received",
            PaymentMethod = method,
            ReferenceNumber = referenceNumber,
            BookingId = bookingId,
            RecordedByUserId = recordedByUserId,
            BankAccountId = bankAccountId,
            TransactionDate = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        });

        await uow.SaveChangesAsync();
        return (true, "Payment posted to ledger.");
    }

    // ── Bank Accounts ───────────────────────────────────────────────────────

    public async Task<IEnumerable<BankAccount>> GetBankAccountsAsync(bool activeOnly = false)
    {
        var q = uow.BankAccounts.Query().AsNoTracking();
        if (activeOnly) q = q.Where(a => a.IsActive);
        return await q.OrderBy(a => a.AccountType).ThenBy(a => a.Name).ToListAsync();
    }

    public async Task<BankAccount?> GetBankAccountAsync(int id) =>
        await uow.BankAccounts.GetByIdAsync(id);

    public async Task<decimal> GetAccountBalanceAsync(int accountId, DateTime? asOf = null)
    {
        var account = await uow.BankAccounts.GetByIdAsync(accountId);
        if (account == null) return 0;

        var q = uow.AccountTransactions.Query()
            .AsNoTracking()
            .Where(t => t.BankAccountId == accountId);

        if (asOf.HasValue) q = q.Where(t => t.TransactionDate <= asOf.Value);

        var credits = await q.Where(t => t.Type == TransactionType.Credit).SumAsync(t => (decimal?)t.Amount) ?? 0;
        var debits  = await q.Where(t => t.Type == TransactionType.Debit).SumAsync(t => (decimal?)t.Amount) ?? 0;
        return account.OpeningBalance + credits - debits;
    }

    public async Task<(bool Success, string Message)> CreateBankAccountAsync(
        string name, BankAccountType accountType, string? accountNumber,
        string? bankName, string? ifscCode, string? description, decimal openingBalance)
    {
        if (string.IsNullOrWhiteSpace(name)) return (false, "Account name is required.");

        var existing = await uow.BankAccounts.Query()
            .AnyAsync(a => a.Name.ToLower() == name.Trim().ToLower());
        if (existing) return (false, $"An account named '{name.Trim()}' already exists.");

        await uow.BankAccounts.AddAsync(new BankAccount
        {
            Name = name.Trim(),
            AccountType = accountType,
            AccountNumber = accountNumber?.Trim(),
            BankName = bankName?.Trim(),
            IFSCCode = ifscCode?.Trim().ToUpper(),
            Description = description?.Trim(),
            OpeningBalance = openingBalance,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        });

        await uow.SaveChangesAsync();
        return (true, $"Bank account '{name.Trim()}' created successfully.");
    }

    public async Task<(bool Success, string Message)> UpdateBankAccountAsync(
        int id, string name, string? accountNumber, string? bankName,
        string? ifscCode, string? description, bool isActive)
    {
        var account = await uow.BankAccounts.GetByIdAsync(id);
        if (account == null) return (false, "Account not found.");

        var nameConflict = await uow.BankAccounts.Query()
            .AnyAsync(a => a.Id != id && a.Name.ToLower() == name.Trim().ToLower());
        if (nameConflict) return (false, $"Another account named '{name.Trim()}' already exists.");

        account.Name = name.Trim();
        account.AccountNumber = accountNumber?.Trim();
        account.BankName = bankName?.Trim();
        account.IFSCCode = ifscCode?.Trim().ToUpper();
        account.Description = description?.Trim();
        account.IsActive = isActive;
        uow.BankAccounts.Update(account);

        await uow.SaveChangesAsync();
        return (true, "Account updated.");
    }

    public async Task<(bool Success, string Message)> TransferFundsAsync(
        int fromAccountId, int toAccountId, decimal amount,
        string description, int recordedByUserId)
    {
        if (fromAccountId == toAccountId) return (false, "Cannot transfer to the same account.");
        if (amount <= 0) return (false, "Transfer amount must be positive.");

        var from = await uow.BankAccounts.GetByIdAsync(fromAccountId);
        var to   = await uow.BankAccounts.GetByIdAsync(toAccountId);
        if (from == null || to == null) return (false, "One or both accounts not found.");

        var now = DateTime.UtcNow;
        var txnRef = $"TRF{now:yyyyMMddHHmmss}";

        await uow.AccountTransactions.AddAsync(new AccountTransaction
        {
            TransactionNumber = GenerateTxnNumber(),
            Type = TransactionType.Debit,
            Source = TransactionSource.Manual,
            Amount = amount,
            Description = $"Transfer to {to.Name}: {description}",
            ReferenceNumber = txnRef,
            RecordedByUserId = recordedByUserId,
            BankAccountId = fromAccountId,
            TransactionDate = now,
            CreatedAt = now
        });

        await uow.AccountTransactions.AddAsync(new AccountTransaction
        {
            TransactionNumber = GenerateTxnNumber(),
            Type = TransactionType.Credit,
            Source = TransactionSource.Manual,
            Amount = amount,
            Description = $"Transfer from {from.Name}: {description}",
            ReferenceNumber = txnRef,
            RecordedByUserId = recordedByUserId,
            BankAccountId = toAccountId,
            TransactionDate = now,
            CreatedAt = now
        });

        await uow.SaveChangesAsync();
        return (true, $"₹{amount:N2} transferred from '{from.Name}' to '{to.Name}'.");
    }

    // ── Ledger ──────────────────────────────────────────────────────────────

    public async Task<(BankAccount? Account, IEnumerable<AccountTransaction> Transactions,
                       decimal OpeningBalance, decimal ClosingBalance)>
        GetLedgerAsync(int accountId, DateTime? from, DateTime? to)
    {
        var account = await uow.BankAccounts.GetByIdAsync(accountId);
        if (account == null) return (null, [], 0, 0);

        // Opening balance = account opening + all transactions before `from`
        var openingBal = account.OpeningBalance;
        if (from.HasValue)
        {
            var priorQ = uow.AccountTransactions.Query()
                .AsNoTracking()
                .Where(t => t.BankAccountId == accountId && t.TransactionDate < from.Value);

            var priorCredits = await priorQ.Where(t => t.Type == TransactionType.Credit).SumAsync(t => (decimal?)t.Amount) ?? 0;
            var priorDebits  = await priorQ.Where(t => t.Type == TransactionType.Debit).SumAsync(t => (decimal?)t.Amount) ?? 0;
            openingBal += priorCredits - priorDebits;
        }

        // Transactions in the period
        var q = uow.AccountTransactions.Query()
            .AsNoTracking()
            .Include(t => t.Booking).ThenInclude(b => b!.Customer)
            .Include(t => t.RecordedBy)
            .Where(t => t.BankAccountId == accountId);

        if (from.HasValue) q = q.Where(t => t.TransactionDate >= from.Value);
        if (to.HasValue)   q = q.Where(t => t.TransactionDate <= to.Value.AddDays(1));

        var txns = await q.OrderBy(t => t.TransactionDate).ThenBy(t => t.Id).ToListAsync();

        var credits = txns.Where(t => t.Type == TransactionType.Credit).Sum(t => t.Amount);
        var debits  = txns.Where(t => t.Type == TransactionType.Debit).Sum(t => t.Amount);
        var closingBal = openingBal + credits - debits;

        return (account, txns, openingBal, closingBal);
    }

    private static string GenerateTxnNumber() =>
        $"TXN{DateTime.UtcNow:yyyyMMddHHmmss}{Random.Shared.Next(100, 999)}";
}
