using BookMyCab.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookMyCab.Web.Controllers.Admin;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[Route("Admin/[controller]/[action]")]
public class FleetController(IAdminService adminService) : Controller
{
    [Route("~/Admin/Fleet")]
    public async Task<IActionResult> Index()
    {
        var vehicles = await adminService.GetAllVehiclesAsync();
        return View(vehicles);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateExpiries(
        int vehicleId,
        DateTime? dlExpiry,
        DateTime? rcExpiry,
        DateTime? pucExpiry,
        DateTime? insuranceExpiry,
        DateTime? fitnessExpiry,
        DateTime? permitExpiry)
    {
        var (success, message) = await adminService.UpdateVehicleExpiriesAsync(
            vehicleId, dlExpiry, rcExpiry, pucExpiry, insuranceExpiry, fitnessExpiry, permitExpiry);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }
}

