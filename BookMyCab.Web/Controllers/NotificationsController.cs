using System.Security.Claims;
using BookMyCab.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookMyCab.Web.Controllers;

[Authorize]
public class NotificationsController(INotificationService notificationService) : Controller
{
    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Index()
    {
        await notificationService.MarkAllReadAsync(CurrentUserId);
        var notifications = await notificationService.GetAllAsync(CurrentUserId);
        return View(notifications);
    }

    [HttpGet]
    public async Task<IActionResult> UnreadCount()
    {
        var count = await notificationService.GetUnreadCountAsync(CurrentUserId);
        return Json(new { count });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRead(int id)
    {
        await notificationService.MarkReadAsync(id, CurrentUserId);
        return Ok();
    }

    [HttpGet]
    public async Task<IActionResult> GetPreview()
    {
        var notifications = (await notificationService.GetAllAsync(CurrentUserId)).Take(50);
        return Json(notifications.Select(n => new
        {
            n.Id,
            n.Title,
            n.Message,
            n.IsRead,
            n.RelatedBookingId,
            CreatedAt = n.CreatedAt.ToLocalTime().ToString("dd MMM, hh:mm tt"),
            TypeName = n.Type.ToString()
        }));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllRead()
    {
        await notificationService.MarkAllReadAsync(CurrentUserId);
        return Ok();
    }
}
