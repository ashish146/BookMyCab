using System.Security.Claims;
using BookMyCab.Application.Interfaces;
using BookMyCab.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookMyCab.Web.Controllers.Admin;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[Route("Admin/[controller]/[action]")]
public class AccountController(IAccountService accountService) : Controller
{
    [Route("~/Admin/Account")]
    public async Task<IActionResult> Index(
        string? from = null, string? to = null,
        string? type = null, string? source = null, int? accountId = null)
    {
        DateTime? fromDate = DateTime.TryParse(from, out var fd) ? fd : null;
        DateTime? toDate   = DateTime.TryParse(to, out var td) ? td : null;
        TransactionType?   typeEnum   = Enum.TryParse<TransactionType>(type, out var t) ? t : null;
        TransactionSource? sourceEnum = Enum.TryParse<TransactionSource>(source, out var s) ? s : null;

        var transactions = await accountService.GetAllAsync(fromDate, toDate, typeEnum, sourceEnum, accountId);
        var (credits, debits, balance) = await accountService.GetSummaryAsync(fromDate, toDate, accountId);
        var bankAccounts = await accountService.GetBankAccountsAsync();

        // Per-account current balances
        var accountBalances = new Dictionary<int, decimal>();
        foreach (var acc in bankAccounts)
            accountBalances[acc.Id] = await accountService.GetAccountBalanceAsync(acc.Id);

        ViewBag.Credits        = credits;
        ViewBag.Debits         = debits;
        ViewBag.Balance        = balance;
        ViewBag.From           = from;
        ViewBag.To             = to;
        ViewBag.Type           = type;
        ViewBag.Source         = source;
        ViewBag.AccountId      = accountId;
        ViewBag.BankAccounts   = bankAccounts.ToList();
        ViewBag.AccountBalances = accountBalances;

        return View(transactions);
    }

    public async Task<IActionResult> Ledger(int id, string? from = null, string? to = null)
    {
        DateTime? fromDate = DateTime.TryParse(from, out var fd) ? fd : null;
        DateTime? toDate   = DateTime.TryParse(to, out var td) ? td : null;

        // Default: current month
        if (fromDate == null && toDate == null)
        {
            var now = DateTime.Today;
            fromDate = new DateTime(now.Year, now.Month, 1);
            toDate   = fromDate.Value.AddMonths(1).AddDays(-1);
        }

        var (account, txns, openingBal, closingBal) = await accountService.GetLedgerAsync(id, fromDate, toDate);
        if (account == null) return NotFound();

        ViewBag.From          = fromDate?.ToString("yyyy-MM-dd");
        ViewBag.To            = toDate?.ToString("yyyy-MM-dd");
        ViewBag.OpeningBalance = openingBal;
        ViewBag.ClosingBalance = closingBal;

        return View((account, txns.ToList()));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddTransaction(
        string type, string source, decimal amount, string description,
        string? paymentMethod, string? referenceNumber, string? notes,
        int? bankAccountId, string? transactionDate)
    {
        var userId = GetUserId();
        if (!Enum.TryParse<TransactionType>(type, out var txType) ||
            !Enum.TryParse<TransactionSource>(source, out var txSource))
        {
            TempData["Error"] = "Invalid transaction type or source.";
            return RedirectToAction(nameof(Index));
        }

        PaymentMethod? method = Enum.TryParse<PaymentMethod>(paymentMethod, out var pm) ? pm : null;
        DateTime? txDate = DateTime.TryParse(transactionDate, out var td) ? td : null;

        var (success, message) = await accountService.AddManualAsync(
            txType, txSource, amount, description, method, referenceNumber, notes, userId,
            bankAccountId > 0 ? bankAccountId : null, txDate);

        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateAccount(
        string name, BankAccountType accountType, string? accountNumber,
        string? bankName, string? ifscCode, string? description, decimal openingBalance)
    {
        var (success, message) = await accountService.CreateBankAccountAsync(
            name, accountType, accountNumber, bankName, ifscCode, description, openingBalance);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateAccount(
        int id, string name, string? accountNumber, string? bankName,
        string? ifscCode, string? description, bool isActive)
    {
        var (success, message) = await accountService.UpdateBankAccountAsync(
            id, name, accountNumber, bankName, ifscCode, description, isActive);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Transfer(
        int fromAccountId, int toAccountId, decimal amount, string description)
    {
        var userId = GetUserId();
        var (success, message) = await accountService.TransferFundsAsync(
            fromAccountId, toAccountId, amount, description, userId);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }

    private int GetUserId()
    {
        var str = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(str, out var id) ? id : 0;
    }
}

