using BookMyCab.Application.Interfaces;
using BookMyCab.Domain.Enums;
using BookMyCab.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookMyCab.Web.Controllers.Admin;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[Route("Admin/[controller]/[action]")]
public class DriversController(IDriverService driverService, IUnitOfWork uow, IWebHostEnvironment env) : Controller
{
    [Route("~/Admin/Drivers")]
    public async Task<IActionResult> Index()
    {
        var drivers = await driverService.GetAllDriversAsync();
        return View(drivers);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Details(int id)
    {
        var driver = await driverService.GetDriverByIdAsync(id);
        if (driver == null) return NotFound();
        ViewBag.CabTypes = await uow.CabTypes.Query().AsNoTracking().OrderBy(c => c.Name).ToListAsync();
        return View(driver);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(AdminEditDriverViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Please check all required fields.";
            return RedirectToAction(nameof(Details), new { id = model.DriverId });
        }
        var (success, message) = await driverService.UpdateDriverAsync(
            model.DriverId, model.FullName, model.Email, model.Phone, model.LicenseNumber, model.LicenseExpiry,
            model.VehicleMake, model.VehicleModel, model.VehicleColor, model.RegistrationNumber,
            model.Year, model.CabTypeId,
            model.InsuranceExpiry, model.PollutionExpiry, model.FitnessExpiry, model.RCExpiry, model.PermitExpiry);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Details), new { id = model.DriverId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePhoto(int id, IFormFile photo)
    {
        if (photo == null || photo.Length == 0)
        {
            TempData["Error"] = "Please select a photo.";
            return RedirectToAction(nameof(Details), new { id });
        }
        var ext = Path.GetExtension(photo.FileName).ToLowerInvariant();
        if (ext is not (".jpg" or ".jpeg" or ".png" or ".gif"))
        {
            TempData["Error"] = "Only JPG, PNG, or GIF files are allowed.";
            return RedirectToAction(nameof(Details), new { id });
        }
        var uploadsDir = Path.Combine(env.WebRootPath, "uploads", "profiles");
        Directory.CreateDirectory(uploadsDir);
        var fileName = $"driver_{id}_{DateTime.UtcNow.Ticks}{ext}";
        var filePath = Path.Combine(uploadsDir, fileName);
        using var stream = System.IO.File.Create(filePath);
        await photo.CopyToAsync(stream);
        var (success, message) = await driverService.UpdateProfilePhotoAsync(id, $"/uploads/profiles/{fileName}");
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var (success, message) = await driverService.ApproveDriverAsync(id);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string remarks)
    {
        var (success, message) = await driverService.RejectDriverAsync(id, remarks);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Block(int id, string? reason)
    {
        var (success, message) = await driverService.BlockDriverAsync(id, reason);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Unblock(int id)
    {
        var (success, message) = await driverService.UnblockDriverAsync(id);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectDocument(int documentId, int driverId, string? reason)
    {
        var (success, message) = await driverService.RejectDocumentAsync(documentId, reason);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Details), new { id = driverId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyDocument(int documentId, int driverId)
    {
        var (success, message) = await driverService.VerifyDocumentAsync(documentId);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Details), new { id = driverId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadDocument(int driverId, DocumentType documentType, IFormFile file, DateTime? expiryDate)
    {
        if (file == null || file.Length == 0)
        {
            TempData["Error"] = "Please select a file to upload.";
            return RedirectToAction(nameof(Details), new { id = driverId });
        }
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext is not (".jpg" or ".jpeg" or ".png" or ".pdf"))
        {
            TempData["Error"] = "Only JPG, PNG, or PDF files are allowed.";
            return RedirectToAction(nameof(Details), new { id = driverId });
        }
        var uploadsDir = Path.Combine(env.WebRootPath, "uploads", "documents");
        Directory.CreateDirectory(uploadsDir);
        var fileName = $"driver_{driverId}_{documentType}_{DateTime.UtcNow.Ticks}{ext}";
        var filePath = Path.Combine(uploadsDir, fileName);
        using var stream = System.IO.File.Create(filePath);
        await file.CopyToAsync(stream);
        var (success, message) = await driverService.UploadDocumentAsync(driverId, documentType, $"/uploads/documents/{fileName}", expiryDate);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Details), new { id = driverId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteDocument(int documentId, int driverId)
    {
        var doc = await uow.Documents.GetByIdAsync(documentId);
        if (doc == null || doc.DriverId != driverId)
        {
            TempData["Error"] = "Document not found.";
            return RedirectToAction(nameof(Details), new { id = driverId });
        }
        var physicalPath = Path.Combine(env.WebRootPath, doc.FilePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (System.IO.File.Exists(physicalPath))
            System.IO.File.Delete(physicalPath);
        uow.Documents.Remove(doc);
        await uow.SaveChangesAsync();
        TempData["Success"] = "Document deleted.";
        return RedirectToAction(nameof(Details), new { id = driverId });
    }
}

