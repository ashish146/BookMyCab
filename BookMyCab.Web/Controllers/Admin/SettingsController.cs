using BookMyCab.Application.Interfaces;
using BookMyCab.Domain.Entities;
using BookMyCab.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookMyCab.Web.Controllers.Admin;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[Route("Admin/[controller]/[action]")]
public class SettingsController(IAdminService adminService) : Controller
{
    [Route("~/Admin/Settings")]
    public async Task<IActionResult> Index()
    {
        var settings = await adminService.GetAllSettingsAsync();
        return View(settings);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSetting(string key, string value, string? description, string? group)
    {
        var (success, message) = await adminService.UpsertSettingAsync(key, value, description, group);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }

    // â”€â”€ Cancellation Policies â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Route("~/Admin/Settings/CancellationPolicies")]
    public async Task<IActionResult> CancellationPolicies()
    {
        var policies = await adminService.GetCancellationPoliciesAsync();
        return View(policies);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveCancellationPolicy(CancellationPolicy policy)
    {
        var (success, message) = await adminService.UpsertCancellationPolicyAsync(policy);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(CancellationPolicies));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCancellationPolicy(int id)
    {
        var (success, message) = await adminService.DeleteCancellationPolicyAsync(id);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(CancellationPolicies));
    }

    // â”€â”€ Notification Templates â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Route("~/Admin/Settings/NotificationTemplates")]
    public async Task<IActionResult> NotificationTemplates()
    {
        var templates = await adminService.GetNotificationTemplatesAsync();
        ViewBag.AllTemplateTypes = Enum.GetValues<NotificationTemplateType>();
        return View(templates);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveNotificationTemplate(NotificationTemplate template)
    {
        var (success, message) = await adminService.UpsertNotificationTemplateAsync(template);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(NotificationTemplates));
    }
}

