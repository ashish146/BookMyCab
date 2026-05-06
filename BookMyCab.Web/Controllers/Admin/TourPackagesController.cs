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
public class TourPackagesController(IAdminService adminService, IUnitOfWork uow) : Controller
{
    [Route("~/Admin/TourPackages")]
    public async Task<IActionResult> Index()
    {
        var packages = await uow.TourPackages.Query()
            .AsNoTracking()
            .OrderBy(t => t.SortOrder).ThenBy(t => t.Name)
            .ToListAsync();
        return View(packages);
    }

    [HttpGet]
    public async Task<IActionResult> Upsert(int? id)
    {
        if (id == null) return View(new TourPackageViewModel());

        var pkg = await uow.TourPackages.GetByIdAsync(id.Value);
        if (pkg == null) return NotFound();

        return View(new TourPackageViewModel
        {
            Id = pkg.Id, Name = pkg.Name, ShortDescription = pkg.ShortDescription,
            Description = pkg.Description, Highlights = pkg.Highlights,
            CoveredPlaces = pkg.CoveredPlaces, BasePrice = pkg.BasePrice,
            DurationHours = pkg.DurationHours, MaxPassengers = pkg.MaxPassengers,
            ImageUrl = pkg.ImageUrl, IconClass = pkg.IconClass,
            IsActive = pkg.IsActive, SortOrder = pkg.SortOrder
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Upsert(TourPackageViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var entity = new TourPackage
        {
            Id = model.Id, Name = model.Name, ShortDescription = model.ShortDescription,
            Description = model.Description, Highlights = model.Highlights,
            CoveredPlaces = model.CoveredPlaces, BasePrice = model.BasePrice,
            DurationHours = model.DurationHours, MaxPassengers = model.MaxPassengers,
            ImageUrl = model.ImageUrl, IconClass = model.IconClass,
            IsActive = model.IsActive, SortOrder = model.SortOrder
        };
        var (success, message) = await adminService.UpsertTourPackageAsync(entity);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, message) = await adminService.DeleteTourPackageAsync(id);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }
}

