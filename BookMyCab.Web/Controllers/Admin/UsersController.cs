using BookMyCab.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookMyCab.Web.Controllers.Admin;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[Route("Admin/[controller]/[action]")]
public class UsersController(IAdminService adminService, IUnitOfWork uow) : Controller
{
    [Route("~/Admin/Users")]
    public async Task<IActionResult> Index()
    {
        var users = await adminService.GetAllUsersAsync();
        return View(users);
    }

    public async Task<IActionResult> Details(int id)
    {
        var user = await uow.Users.Query()
            .AsNoTracking()
            .Include(u => u.Bookings).ThenInclude(b => b.CabType)
            .Include(u => u.ReviewsGiven).ThenInclude(r => r.Booking)
            .FirstOrDefaultAsync(u => u.Id == id);
        if (user == null) return NotFound();
        return View(user);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id)
    {
        var (success, message) = await adminService.ToggleUserActiveAsync(id);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Blacklist(int id, string reason)
    {
        var (success, message) = await adminService.BlacklistUserAsync(id, reason);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Unblacklist(int id)
    {
        var (success, message) = await adminService.UnblacklistUserAsync(id);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Details), new { id });
    }
}

