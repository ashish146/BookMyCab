using System.Security.Claims;
using BookMyCab.Application.Interfaces;
using BookMyCab.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookMyCab.Web.Controllers.Admin;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[Route("Admin/[controller]/[action]")]
public class DisputesController(IAdminService adminService) : Controller
{
    [Route("~/Admin/Disputes")]
    public async Task<IActionResult> Index(string? status = null)
    {
        var disputes = await adminService.GetAllDisputesAsync(status);
        ViewBag.Status = status;
        return View(disputes);
    }

    public async Task<IActionResult> Details(int id)
    {
        var dispute = await adminService.GetDisputeByIdAsync(id);
        if (dispute == null) return NotFound();
        return View(dispute);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int disputeId, DisputeStatus status, string? adminNote, string? resolution)
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        int.TryParse(userIdStr, out var adminId);
        var (success, message) = await adminService.UpdateDisputeAsync(disputeId, status, adminNote, resolution, adminId);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Details), new { id = disputeId });
    }
}

