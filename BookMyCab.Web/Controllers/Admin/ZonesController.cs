using BookMyCab.Application.Interfaces;
using BookMyCab.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookMyCab.Web.Controllers.Admin;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[Route("Admin/[controller]/[action]")]
public class ZonesController(IAdminService adminService) : Controller
{
    [Route("~/Admin/Zones")]
    public async Task<IActionResult> Index()
    {
        var zones = await adminService.GetServiceZonesAsync();
        return View(zones);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(ServiceZone zone)
    {
        var (success, message) = await adminService.UpsertServiceZoneAsync(zone);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, message) = await adminService.DeleteServiceZoneAsync(id);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }
}

