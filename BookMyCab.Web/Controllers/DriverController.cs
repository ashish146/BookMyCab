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

    public async Task<IActionResult> Dashboard()
    {
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null)
            return RedirectToAction(nameof(Register));

        var earnings = await driverService.GetEarningsSummaryAsync(driver.Id);
        var recentBookings = await driverService.GetDriverBookingsAsync(driver.Id);
        var pendingRequests = await driverService.GetPendingRequestsAsync(driver.Id);

        return View(new DriverDashboardViewModel
        {
            Driver = driver,
            Earnings = earnings,
            RecentBookings = recentBookings.Take(5),
            PendingRequests = pendingRequests
        });
    }

    [HttpGet]
    public async Task<IActionResult> Register()
    {
        var existing = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (existing != null) return RedirectToAction(nameof(Dashboard));

        return View(new DriverRegisterViewModel
        {
            CabTypes = await uow.CabTypes.FindAllAsync(c => c.IsActive)
        });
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

    public async Task<IActionResult> Requests()
    {
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null) return RedirectToAction(nameof(Register));

        var requests = await driverService.GetPendingRequestsAsync(driver.Id);
        return View(requests);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(int bookingId)
    {
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null) return Forbid();

        var (success, message) = await driverService.AcceptBookingAsync(bookingId, driver.Id);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Requests));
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

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> StartTrip(int bookingId)
    {
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null) return Forbid();

        var (success, message) = await driverService.StartTripAsync(bookingId, driver.Id);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Dashboard));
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

    [HttpPost]
    public async Task<IActionResult> ToggleStatus()
    {
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null) return Json(new { success = false });

        var status = await driverService.ToggleOnlineStatusAsync(driver.Id);
        return Json(new { success = true, status = status.ToString() });
    }

    public async Task<IActionResult> Earnings()
    {
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null) return RedirectToAction(nameof(Register));

        var summary = await driverService.GetEarningsSummaryAsync(driver.Id);
        var recentBookings = await driverService.GetDriverBookingsAsync(driver.Id);
        ViewBag.Summary = summary;
        ViewBag.Driver = driver;
        return View(recentBookings);
    }

    public async Task<IActionResult> Documents()
    {
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null) return RedirectToAction(nameof(Register));

        var docs = await uow.Documents.Query()
            .AsNoTracking()
            .Where(d => d.DriverId == driver.Id)
            .ToListAsync();

        ViewBag.Driver = driver;
        return View(docs);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadDocument(DocumentType documentType, IFormFile file)
    {
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null) return Forbid();

        if (file == null || file.Length == 0)
        {
            TempData["Error"] = "Please select a file to upload.";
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
        using var stream = System.IO.File.Create(filePath);
        await file.CopyToAsync(stream);

        var (success, message) = await driverService.UploadDocumentAsync(driver.Id, documentType, $"/uploads/documents/{fileName}");
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Documents));
    }

    public async Task<IActionResult> Ratings()
    {
        var driver = await driverService.GetDriverByUserIdAsync(CurrentUserId);
        if (driver == null) return RedirectToAction(nameof(Register));

        var reviews = await uow.Reviews.Query()
            .AsNoTracking()
            .Where(r => r.DriverId == driver.Id)
            .Include(r => r.Customer)
            .Include(r => r.Booking)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        ViewBag.Driver = driver;
        return View(reviews);
    }
}
