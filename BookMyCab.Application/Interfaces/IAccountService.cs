using BookMyCab.Domain.Entities;
using BookMyCab.Domain.Enums;

namespace BookMyCab.Application.Interfaces;

public interface IAccountService
{
    // ── Transactions ────────────────────────────────────────────────────────
    Task<IEnumerable<AccountTransaction>> GetAllAsync(
        DateTime? from = null, DateTime? to = null,
        TransactionType? type = null, TransactionSource? source = null,
        int? bankAccountId = null);

    Task<(decimal Credits, decimal Debits, decimal Balance)> GetSummaryAsync(
        DateTime? from = null, DateTime? to = null, int? bankAccountId = null);

    Task<(bool Success, string Message)> AddManualAsync(
        TransactionType type, TransactionSource source, decimal amount,
        string description, PaymentMethod? paymentMethod, string? referenceNumber,
        string? notes, int recordedByUserId, int? bankAccountId = null,
        DateTime? transactionDate = null);

    Task<(bool Success, string Message)> PostBookingPaymentAsync(
        int bookingId, int bankAccountId, PaymentMethod method, decimal amount,
        int recordedByUserId, string? referenceNumber = null);

    // ── Bank Accounts ───────────────────────────────────────────────────────
    Task<IEnumerable<BankAccount>> GetBankAccountsAsync(bool activeOnly = false);
    Task<BankAccount?> GetBankAccountAsync(int id);
    Task<decimal> GetAccountBalanceAsync(int accountId, DateTime? asOf = null);

    Task<(bool Success, string Message)> CreateBankAccountAsync(
        string name, BankAccountType accountType, string? accountNumber,
        string? bankName, string? ifscCode, string? description, decimal openingBalance);

    Task<(bool Success, string Message)> UpdateBankAccountAsync(
        int id, string name, string? accountNumber, string? bankName,
        string? ifscCode, string? description, bool isActive);

    Task<(bool Success, string Message)> TransferFundsAsync(
        int fromAccountId, int toAccountId, decimal amount,
        string description, int recordedByUserId);

    // ── Ledger ──────────────────────────────────────────────────────────────
    Task<(BankAccount? Account, IEnumerable<AccountTransaction> Transactions,
          decimal OpeningBalance, decimal ClosingBalance)>
        GetLedgerAsync(int accountId, DateTime? from, DateTime? to);
}
