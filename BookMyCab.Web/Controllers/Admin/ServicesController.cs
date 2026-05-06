using BookMyCab.Application.Interfaces;
using BookMyCab.Domain.Entities;
using BookMyCab.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookMyCab.Web.Controllers.Admin;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[Route("Admin/[controller]/[action]")]
public class ServicesController(IAdminService adminService, IUnitOfWork uow) : Controller
{
    [Route("~/Admin/Services")]
    public async Task<IActionResult> Index()
    {
        var services = await uow.ServiceOfferings.Query()
            .AsNoTracking()
            .OrderBy(s => s.SortOrder).ThenBy(s => s.Name)
            .ToListAsync();
        return View(services);
    }

    [HttpGet]
    public async Task<IActionResult> Upsert(int? id)
    {
        if (id == null) return View(new ServiceOfferingViewModel());

        var svc = await uow.ServiceOfferings.GetByIdAsync(id.Value);
        if (svc == null) return NotFound();

        return View(new ServiceOfferingViewModel
        {
            Id = svc.Id, Name = svc.Name, ShortDescription = svc.ShortDescription,
            Description = svc.Description, Features = svc.Features,
            IconClass = svc.IconClass, GradientStyle = svc.GradientStyle,
            IsActive = svc.IsActive, SortOrder = svc.SortOrder
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Upsert(ServiceOfferingViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var entity = new ServiceOffering
        {
            Id = model.Id, Name = model.Name, ShortDescription = model.ShortDescription,
            Description = model.Description, Features = model.Features,
            IconClass = model.IconClass, GradientStyle = model.GradientStyle,
            IsActive = model.IsActive, SortOrder = model.SortOrder
        };
        var (success, message) = await adminService.UpsertServiceOfferingAsync(entity);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, message) = await adminService.DeleteServiceOfferingAsync(id);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }
}

