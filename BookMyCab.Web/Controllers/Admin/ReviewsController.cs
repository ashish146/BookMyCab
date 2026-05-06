using BookMyCab.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookMyCab.Web.Controllers.Admin;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[Route("Admin/[controller]/[action]")]
public class ReviewsController(IAdminService adminService) : Controller
{
    [Route("~/Admin/Reviews")]
    public async Task<IActionResult> Index(bool? flagged = null)
    {
        var reviews = await adminService.GetAllReviewsAsync(flagged);
        ViewBag.FlaggedOnly = flagged;
        return View(reviews);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Flag(int id, string reason)
    {
        var (success, message) = await adminService.FlagReviewAsync(id, reason);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Unflag(int id)
    {
        var (success, message) = await adminService.UnflagReviewAsync(id);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, message) = await adminService.DeleteReviewAsync(id);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }
}

