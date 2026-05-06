using System.Security.Claims;
using System.Text;
using BookMyCab.Application.Interfaces;
using BookMyCab.Domain.Entities;
using BookMyCab.Domain.Enums;
using BookMyCab.Web.Hubs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace BookMyCab.Web.Controllers.Admin;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[Route("Admin/[controller]/[action]")]
public class BookingsController(
    IBookingService bookingService,
    IDriverService driverService,
    IAccountService accountService,
    IHubContext<BookingHub> hubContext) : Controller
{
    [Route("~/Admin/Bookings")]
    public async Task<IActionResult> Index(string? status = null, string? dateRange = null, Guid? groupId = null)
    {
        var allBookings = (await bookingService.GetAllBookingsAsync()).ToList();
        IEnumerable<Booking> filtered = allBookings;

        if (groupId.HasValue)
        {
            filtered = filtered.Where(b => b.GroupBookingId == groupId);
            ViewBag.GroupId = groupId;
            ViewBag.AllBookings = allBookings;
            return View(filtered.OrderByDescending(b => b.Id));
        }

        if (!string.IsNullOrEmpty(status) && Enum.TryParse<BookingStatus>(status, out var statusEnum))
            filtered = filtered.Where(b => b.Status == statusEnum);

        if (!string.IsNullOrEmpty(dateRange))
        {
            var now = DateTime.Now;
            var daysToSunday = ((int)DayOfWeek.Sunday - (int)now.DayOfWeek + 7) % 7;
            var thisWeekEnd  = now.Date.AddDays(daysToSunday).AddDays(1).AddTicks(-1);
            var nextMonday   = thisWeekEnd.Date.AddDays(1);
            var nextSunday   = nextMonday.AddDays(6).AddDays(1).AddTicks(-1);
            var monthEnd     = new DateTime(now.Year, now.Month, DateTime.DaysInMonth(now.Year, now.Month), 23, 59, 59);

            filtered = dateRange switch
            {
                "next24h"     => filtered.Where(b => b.Status != BookingStatus.Cancelled && b.Status != BookingStatus.Completed && b.ScheduledAt >= now && b.ScheduledAt < now.AddHours(24)),
                "thisWeek"    => filtered.Where(b => b.Status != BookingStatus.Cancelled && b.Status != BookingStatus.Completed && b.ScheduledAt >= now && b.ScheduledAt <= thisWeekEnd),
                "nextWeek"    => filtered.Where(b => b.Status != BookingStatus.Cancelled && b.Status != BookingStatus.Completed && b.ScheduledAt >= nextMonday && b.ScheduledAt <= nextSunday),
                "restOfMonth" => filtered.Where(b => b.Status != BookingStatus.Cancelled && b.Status != BookingStatus.Completed && b.ScheduledAt >= now && b.ScheduledAt <= monthEnd),
                _             => filtered
            };
        }

        ViewBag.Status     = status;
        ViewBag.DateRange  = dateRange;
        ViewBag.AllBookings = allBookings;
        return View(filtered.OrderByDescending(b => b.Id));
    }

    public async Task<IActionResult> Details(int id)
    {
        var booking = await bookingService.GetBookingByIdAsync(id);
        if (booking == null) return NotFound();
        var drivers = await driverService.GetAllDriversAsync();
        ViewBag.Drivers = drivers.Where(d => d.Status == DriverStatus.Approved).ToList();
        ViewBag.AuditLogs = (await bookingService.GetBookingAuditLogsAsync(id)).ToList();
        return View(booking);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateDistance(int bookingId, double actualDistanceKm, string? remarks)
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdStr, out var userId))
        {
            TempData["Error"] = "Unable to identify user.";
            return RedirectToAction(nameof(Details), new { id = bookingId });
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var (success, message) = await bookingService.UpdateActualDistanceAsync(bookingId, actualDistanceKm, remarks, userId, ip);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Details), new { id = bookingId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePayment(int bookingId, PaymentMethod method, decimal paidAmount,
        string? transactionReference, string? notes, PaymentStatus? forceStatus)
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdStr, out var userId))
        {
            TempData["Error"] = "Unable to identify user.";
            return RedirectToAction(nameof(Details), new { id = bookingId });
        }

        // Capture previous paid amount before updating
        var bookingBefore = await bookingService.GetBookingByIdAsync(bookingId);
        var prevPaid = bookingBefore?.Payment?.PaidAmount ?? 0m;

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var (success, message) = await bookingService.UpdatePaymentAsync(
            bookingId, method, paidAmount, transactionReference, notes, forceStatus, userId, ip);
        TempData[success ? "Success" : "Error"] = message;

        // Auto-post to ledger when new money is being collected
        if (success && paidAmount > prevPaid && forceStatus is null or PaymentStatus.Paid or PaymentStatus.PartiallyPaid)
        {
            var delta = paidAmount - prevPaid;
            var accounts = await accountService.GetBankAccountsAsync(activeOnly: true);
            var targetAccount = method switch
            {
                PaymentMethod.UPI  => accounts.FirstOrDefault(a => a.AccountType == BankAccountType.Digital),
                PaymentMethod.Card => accounts.FirstOrDefault(a => a.AccountType == BankAccountType.Bank),
                _                  => accounts.FirstOrDefault(a => a.AccountType == BankAccountType.Cash)
            };
            if (targetAccount != null)
                await accountService.PostBookingPaymentAsync(bookingId, targetAccount.Id, method, delta, userId, transactionReference);
        }

        return RedirectToAction(nameof(Details), new { id = bookingId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(int bookingId, int driverId)
    {
        if (driverId <= 0)
        {
            TempData["Error"] = "Please select a driver before assigning.";
            return RedirectToAction(nameof(Details), new { id = bookingId });
        }
        var (success, message) = await bookingService.AssignDriverAsync(bookingId, driverId);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Details), new { id = bookingId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, BookingStatus status, string? remarks = null)
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        int? userId = int.TryParse(userIdStr, out var uid) ? uid : null;

        var booking = await bookingService.GetBookingByIdAsync(id);
        if (booking == null)
        {
            TempData["Error"] = "Booking not found.";
            return RedirectToAction(nameof(Index));
        }

        var (success, message) = await bookingService.UpdateBookingStatusAsync(id, status, userId, remarks);
        TempData[success ? "Success" : "Error"] = message;

        if (success)
        {
            await hubContext.Clients.Group($"user-{booking.CustomerId}").SendAsync("BookingStatusChanged", new
            {
                bookingId = id,
                bookingNumber = booking.BookingNumber,
                status = status.ToString(),
                remarks
            });

            await hubContext.Clients.Group("admin").SendAsync("BookingUpdated", new
            {
                bookingId = id,
                bookingNumber = booking.BookingNumber,
                status = status.ToString()
            });
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddExtraCharge(int bookingId, ExtraChargeType type, string? description, decimal amount)
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdStr, out var userId))
        {
            TempData["Error"] = "Unable to identify user.";
            return RedirectToAction(nameof(Details), new { id = bookingId });
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var (success, message) = await bookingService.AddExtraChargeAsync(bookingId, type, description, amount, userId, ip);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Details), new { id = bookingId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveExtraCharge(int bookingId, int extraChargeId)
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdStr, out var userId))
        {
            TempData["Error"] = "Unable to identify user.";
            return RedirectToAction(nameof(Details), new { id = bookingId });
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var (success, message) = await bookingService.RemoveExtraChargeAsync(bookingId, extraChargeId, userId, ip);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Details), new { id = bookingId });
    }

    [Route("~/Admin/Bookings/Calendar")]
    [HttpGet]
    public async Task<IActionResult> Calendar()
    {
        var bookings = await bookingService.GetAllBookingsAsync();
        var events = bookings
            .Where(b => b.Status != BookingStatus.Cancelled)
            .Select(b => new
            {
                id = b.Id,
                title = $"#{b.BookingNumber} â€” {b.Customer?.FullName ?? "?"}",
                start = b.ScheduledAt.ToString("yyyy-MM-ddTHH:mm:ss"),
                end = b.CompletedAt.HasValue ? b.CompletedAt.Value.ToString("yyyy-MM-ddTHH:mm:ss") : b.ScheduledAt.AddHours(2).ToString("yyyy-MM-ddTHH:mm:ss"),
                color = b.Status switch
                {
                    BookingStatus.Completed => "#10b981",
                    BookingStatus.OnTrip => "#f59e0b",
                    BookingStatus.DriverAssigned => "#6366f1",
                    BookingStatus.Confirmed => "#3b82f6",
                    BookingStatus.Pending => "#94a3b8",
                    _ => "#6b7280"
                },
                url = $"/Admin/Bookings/Details/{b.Id}"
            });
        return View(events);
    }

    [HttpGet]
    public async Task<IActionResult> ExportCsv(string? status = null, string? dateRange = null)
    {
        var all = await bookingService.GetAllBookingsAsync();
        if (!string.IsNullOrEmpty(status) && Enum.TryParse<BookingStatus>(status, out var statusEnum))
            all = all.Where(b => b.Status == statusEnum);

        if (!string.IsNullOrEmpty(dateRange))
        {
            var now = DateTime.Now;
            var daysToSunday = ((int)DayOfWeek.Sunday - (int)now.DayOfWeek + 7) % 7;
            var thisWeekEnd  = now.Date.AddDays(daysToSunday).AddDays(1).AddTicks(-1);
            var nextMonday   = thisWeekEnd.Date.AddDays(1);
            var nextSunday   = nextMonday.AddDays(6).AddDays(1).AddTicks(-1);
            var monthEnd     = new DateTime(now.Year, now.Month, DateTime.DaysInMonth(now.Year, now.Month), 23, 59, 59);
            all = dateRange switch
            {
                "next24h"     => all.Where(b => b.Status != BookingStatus.Cancelled && b.Status != BookingStatus.Completed && b.ScheduledAt >= now && b.ScheduledAt < now.AddHours(24)),
                "thisWeek"    => all.Where(b => b.Status != BookingStatus.Cancelled && b.Status != BookingStatus.Completed && b.ScheduledAt >= now && b.ScheduledAt <= thisWeekEnd),
                "nextWeek"    => all.Where(b => b.Status != BookingStatus.Cancelled && b.Status != BookingStatus.Completed && b.ScheduledAt >= nextMonday && b.ScheduledAt <= nextSunday),
                "restOfMonth" => all.Where(b => b.Status != BookingStatus.Cancelled && b.Status != BookingStatus.Completed && b.ScheduledAt >= now && b.ScheduledAt <= monthEnd),
                _             => all
            };
        }

        var csv = new StringBuilder();
        csv.AppendLine("Booking #,Customer,Driver,Pickup,Drop,Scheduled,Cab Type,Fare,Status,Payment");
        foreach (var b in all)
        {
            var cols = new string[]
            {
                b.BookingNumber,
                $"\"{b.Customer?.FullName}\"",
                $"\"{b.Driver?.User?.FullName ?? "â€”"}\"",
                $"\"{b.PickupAddress}\"",
                $"\"{b.DropAddress ?? "â€”"}\"",
                b.ScheduledAt.ToString("yyyy-MM-dd HH:mm"),
                b.CabType?.Name ?? string.Empty,
                (b.FinalFare ?? b.EstimatedFare).ToString("F2"),
                b.Status.ToString(),
                b.Payment?.Status.ToString() ?? "â€”"
            };
            csv.AppendLine(string.Join(",", cols));
        }
        return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv",
            $"Bookings_{DateTime.Today:yyyyMMdd}.csv");
    }
}

