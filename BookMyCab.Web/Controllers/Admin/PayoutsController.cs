using System.Security.Claims;
using BookMyCab.Application.Interfaces;
using BookMyCab.Domain.Entities;
using BookMyCab.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookMyCab.Web.Controllers.Admin;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[Route("Admin/[controller]/[action]")]
public class PayoutsController(IAdminService adminService, IUnitOfWork uow) : Controller
{
    [Route("~/Admin/Payouts")]
    public async Task<IActionResult> Index(int? driverId = null)
    {
        var payouts = await adminService.GetPayoutsAsync(driverId);
        var drivers = await uow.Drivers.Query()
            .AsNoTracking()
            .Include(d => d.User)
            .Where(d => d.Status == DriverStatus.Approved)
            .OrderBy(d => d.User.FullName)
            .ToListAsync();
        ViewBag.Drivers = drivers;
        ViewBag.DriverId = driverId;
        return View(payouts);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int driverId, decimal amount, string? paymentMethod,
        string? notes, DateTime periodFrom, DateTime periodTo)
    {
        var payout = new DriverPayout
        {
            DriverId = driverId,
            Amount = amount,
            PaymentMethod = paymentMethod,
            Notes = notes,
            PeriodFrom = periodFrom,
            PeriodTo = periodTo,
            Status = PayoutStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
        var (success, message) = await adminService.CreatePayoutAsync(payout);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int payoutId, PayoutStatus status,
        string? txRef, string? notes)
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        int.TryParse(userIdStr, out var adminId);
        var (success, message) = await adminService.UpdatePayoutStatusAsync(payoutId, status, txRef, notes, adminId);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }
}

