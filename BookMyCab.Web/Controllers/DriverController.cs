using System.Security.Claims;
using BookMyCab.Application.Interfaces;
using BookMyCab.Domain.Enums;
using BookMyCab.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookMyCab.Web.Controllers;

[Area("Driver")]
[Authorize(Roles = "Driver")]
[Route("Driver/[action]")]
public class DriverController(IDriverService driverService, IUnitOfWork uow, IWebHostEnvironment env) : Controller
{
    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // ── Dashboard ─────────────────────────────────────────────────────────────

    public async Task<IActionResult> Dashboard()
    {
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null) return RedirectToAction(nameof(Register));

        var earnings = await driverService.GetEarningsSummaryAsync(driver.Id);
        var recentBookings = await driverService.GetDriverBookingsAsync(driver.Id);
        var pendingRequests = await driverService.GetPendingRequestsAsync(driver.Id);
        var activeBooking = await driverService.GetActiveBookingAsync(driver.Id);

        return View(new DriverDashboardViewModel
        {
            Driver = driver,
            Earnings = earnings,
            RecentBookings = recentBookings.Take(5),
            PendingRequests = pendingRequests,
            ActiveBooking = activeBooking
        });
    }

    // ── Registration ──────────────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Register()
    {
        var existing = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (existing != null) return RedirectToAction(nameof(Dashboard));
        return View(new DriverRegisterViewModel { CabTypes = await uow.CabTypes.FindAllAsync(c => c.IsActive) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(DriverRegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.CabTypes = await uow.CabTypes.FindAllAsync(c => c.IsActive);
            return View(model);
        }
        var (success, message) = await driverService.RegisterDriverAsync(
            CurrentUserId, model.LicenseNumber, model.VehicleMake, model.VehicleModel,
            model.VehicleColor, model.RegistrationNumber, model.Year, model.CabTypeId);
        TempData[success ? "Success" : "Error"] = message;
        return success ? RedirectToAction(nameof(Dashboard)) : View(model);
    }

    // ── Ride Requests ─────────────────────────────────────────────────────────

    public async Task<IActionResult> Requests()
    {
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null) return RedirectToAction(nameof(Register));
        return View(await driverService.GetPendingRequestsAsync(driver.Id));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(int bookingId)
    {
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null) return Forbid();
        var (success, message) = await driverService.AcceptBookingAsync(bookingId, driver.Id);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(success ? nameof(AssignedTrip) : nameof(Requests));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int bookingId)
    {
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null) return Forbid();
        var (success, message) = await driverService.RejectBookingAsync(bookingId, driver.Id);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Requests));
    }

    // ── Active / Assigned Trip ────────────────────────────────────────────────

    public async Task<IActionResult> AssignedTrip()
    {
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null) return RedirectToAction(nameof(Register));
        var booking = await driverService.GetActiveBookingAsync(driver.Id);
        if (booking == null)
        {
            TempData["Info"] = "No active trip at the moment.";
            return RedirectToAction(nameof(Dashboard));
        }
        ViewBag.Driver = driver;
        return View(booking);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> StartTrip(int bookingId)
    {
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null) return Forbid();
        var (success, message) = await driverService.StartTripAsync(bookingId, driver.Id);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(AssignedTrip));
    }

    [HttpGet]
    public IActionResult EndTrip(int bookingId) =>
        View(new EndTripViewModel { BookingId = bookingId });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EndTrip(EndTripViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null) return Forbid();
        var (success, message) = await driverService.EndTripAsync(model.BookingId, driver.Id, model.ActualKm);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Dashboard));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelTrip(int bookingId, string reason)
    {
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null) return Forbid();
        var (success, message) = await driverService.CancelAssignedTripAsync(bookingId, driver.Id, reason ?? "Driver cancelled");
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Dashboard));
    }

    // ── Trip History & Detail ─────────────────────────────────────────────────

    public async Task<IActionResult> TripDetail(int id)
    {
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null) return RedirectToAction(nameof(Register));
        var booking = await driverService.GetTripDetailAsync(id, driver.Id);
        if (booking == null) return NotFound();
        return View(booking);
    }

    // ── Online Status ─────────────────────────────────────────────────────────

    [HttpPost]
    public async Task<IActionResult> ToggleStatus()
    {
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null) return Json(new { success = false });
        var status = await driverService.ToggleOnlineStatusAsync(driver.Id);
        return Json(new { success = true, status = status.ToString() });
    }

    // ── Earnings ──────────────────────────────────────────────────────────────

    public async Task<IActionResult> Earnings(string? period)
    {
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null) return RedirectToAction(nameof(Register));

        var summary = await driverService.GetEarningsSummaryAsync(driver.Id);
        var allBookings = await driverService.GetDriverBookingsAsync(driver.Id);

        var completed = allBookings.Where(b => b.Status == Domain.Enums.BookingStatus.Completed);
        completed = period switch
        {
            "today"   => completed.Where(b => b.CompletedAt?.Date == DateTime.UtcNow.Date),
            "week"    => completed.Where(b => b.CompletedAt?.Date >= DateTime.UtcNow.Date.AddDays(-7)),
            "month"   => completed.Where(b => b.CompletedAt?.Date >= new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1)),
            _         => completed
        };

        ViewBag.Summary = summary;
        ViewBag.Driver = driver;
        ViewBag.Period = period ?? "all";
        return View(completed);
    }

    // ── Documents ─────────────────────────────────────────────────────────────

    public async Task<IActionResult> Documents()
    {
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null) return RedirectToAction(nameof(Register));
        var docs = await uow.Documents.Query().AsNoTracking()
            .Where(d => d.DriverId == driver.Id).ToListAsync();
        ViewBag.Driver = driver;
        return View(docs);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadDocument(DocumentType documentType, IFormFile file, DateTime? expiryDate)
    {
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null) return Forbid();

        if (file == null || file.Length == 0)
        {
            TempData["Error"] = "Please select a file to upload.";
            return RedirectToAction(nameof(Documents));
        }
        const long maxBytes = 5 * 1024 * 1024;
        if (file.Length > maxBytes)
        {
            TempData["Error"] = "File size must be under 5 MB.";
            return RedirectToAction(nameof(Documents));
        }
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext is not (".jpg" or ".jpeg" or ".png" or ".pdf"))
        {
            TempData["Error"] = "Only JPG, PNG, or PDF files are allowed.";
            return RedirectToAction(nameof(Documents));
        }

        var uploadsDir = Path.Combine(env.WebRootPath, "uploads", "documents");
        Directory.CreateDirectory(uploadsDir);
        var fileName = $"{driver.Id}_{documentType}_{DateTime.UtcNow.Ticks}{ext}";
        var filePath = Path.Combine(uploadsDir, fileName);
        await using var stream = System.IO.File.Create(filePath);
        await file.CopyToAsync(stream);

        var (success, message) = await driverService.UploadDocumentAsync(
            driver.Id, documentType, $"/uploads/documents/{fileName}", expiryDate);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Documents));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateDocumentExpiry(DocumentType documentType, DateTime expiryDate)
    {
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null) return Forbid();
        var (success, message) = await driverService.UpdateDocumentExpiryAsync(driver.Id, documentType, expiryDate);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Documents));
    }

    // ── Vehicle ───────────────────────────────────────────────────────────────

    public async Task<IActionResult> VehicleDetails()
    {
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null) return RedirectToAction(nameof(Register));
        return View(driver);
    }

    [HttpGet]
    public async Task<IActionResult> EditVehicle()
    {
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null) return RedirectToAction(nameof(Register));
        var v = driver.Vehicle;
        var model = new EditVehicleViewModel
        {
            DriverId      = driver.Id,
            Make          = v?.Make ?? string.Empty,
            Model         = v?.Model ?? string.Empty,
            Color         = v?.Color ?? string.Empty,
            RegistrationNumber = v?.RegistrationNumber ?? string.Empty,
            Year          = v?.Year ?? DateTime.Now.Year,
            CabTypeId     = v?.CabTypeId ?? 0,
            InsuranceExpiry  = v?.InsuranceExpiry,
            PollutionExpiry  = v?.PollutionExpiry,
            FitnessExpiry    = v?.FitnessExpiry,
            RCExpiry         = v?.RCExpiry,
            PermitExpiry     = v?.PermitExpiry,
            CabTypes      = await uow.CabTypes.FindAllAsync(c => c.IsActive)
        };
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditVehicle(EditVehicleViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.CabTypes = await uow.CabTypes.FindAllAsync(c => c.IsActive);
            return View(model);
        }
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null) return Forbid();

        var (success, message) = await driverService.UpdateVehicleAsync(
            driver.Id, model.Make, model.Model, model.Color,
            model.RegistrationNumber, model.Year, model.CabTypeId,
            model.InsuranceExpiry, model.PollutionExpiry,
            model.FitnessExpiry, model.RCExpiry, model.PermitExpiry);
        TempData[success ? "Success" : "Error"] = message;
        return success ? RedirectToAction(nameof(VehicleDetails)) : View(model);
    }

    // ── Ratings ───────────────────────────────────────────────────────────────

    public async Task<IActionResult> Ratings()
    {
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null) return RedirectToAction(nameof(Register));

        var reviews = await uow.Reviews.Query().AsNoTracking()
            .Where(r => r.DriverId == driver.Id)
            .Include(r => r.Customer)
            .Include(r => r.Booking)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        ViewBag.Driver = driver;
        return View(reviews);
    }

    // ── Payouts ───────────────────────────────────────────────────────────────

    public async Task<IActionResult> Payouts()
    {
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null) return RedirectToAction(nameof(Register));

        var summary = await driverService.GetEarningsSummaryAsync(driver.Id);
        var history = await driverService.GetDriverPayoutsAsync(driver.Id);

        return View(new PayoutRequestViewModel
        {
            AvailableEarnings = driver.TotalEarnings,
            PayoutHistory     = history
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestPayout(PayoutRequestViewModel model)
    {
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null) return Forbid();

        if (!ModelState.IsValid)
        {
            model.AvailableEarnings = driver.TotalEarnings;
            model.PayoutHistory = await driverService.GetDriverPayoutsAsync(driver.Id);
            return View(nameof(Payouts), model);
        }

        var (success, message) = await driverService.RequestPayoutAsync(
            driver.Id, model.Amount, model.PeriodFrom, model.PeriodTo);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Payouts));
    }

    // ── Profile Photo ─────────────────────────────────────────────────────────

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfilePhoto(IFormFile photo)
    {
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null) return Forbid();

        if (photo == null || photo.Length == 0)
        {
            TempData["Error"] = "Please select an image.";
            return RedirectToAction(nameof(VehicleDetails));
        }
        const long maxBytes = 2 * 1024 * 1024;
        if (photo.Length > maxBytes) { TempData["Error"] = "Photo must be under 2 MB."; return RedirectToAction(nameof(VehicleDetails)); }
        var ext = Path.GetExtension(photo.FileName).ToLowerInvariant();
        if (ext is not (".jpg" or ".jpeg" or ".png"))
        {
            TempData["Error"] = "Only JPG or PNG images are allowed.";
            return RedirectToAction(nameof(VehicleDetails));
        }

        var dir = Path.Combine(env.WebRootPath, "uploads", "profiles");
        Directory.CreateDirectory(dir);
        var fileName = $"driver_{driver.Id}_{DateTime.UtcNow.Ticks}{ext}";
        var filePath = Path.Combine(dir, fileName);
        await using var stream = System.IO.File.Create(filePath);
        await photo.CopyToAsync(stream);

        var (success, message) = await driverService.UpdateProfilePhotoAsync(driver.Id, $"/uploads/profiles/{fileName}");
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(VehicleDetails));
    }
}
