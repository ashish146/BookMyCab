using BookMyCab.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookMyCab.Web.Controllers.Admin;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[Route("Admin/[controller]/[action]")]
public class AuditLogsController(IUnitOfWork uow) : Controller
{
    [Route("~/Admin/AuditLogs")]
    public async Task<IActionResult> Index(string? action = null, string? entity = null)
    {
        var query = uow.AuditLogs.Query()
            .AsNoTracking()
            .Include(a => a.User)
            .OrderByDescending(a => a.CreatedAt)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(action))
            query = query.Where(a => a.Action.Contains(action));

        if (!string.IsNullOrWhiteSpace(entity))
            query = query.Where(a => a.EntityName == entity);

        var logs = await query.Take(500).ToListAsync();

        ViewBag.ActionFilter = action;
        ViewBag.EntityFilter = entity;
        ViewBag.EntityNames = await uow.AuditLogs.Query()
            .Select(a => a.EntityName)
            .Distinct()
            .OrderBy(e => e)
            .ToListAsync();

        return View(logs);
    }
}

