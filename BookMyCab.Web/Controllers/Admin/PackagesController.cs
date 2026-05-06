using BookMyCab.Application.Interfaces;
using BookMyCab.Domain.Entities;
using BookMyCab.Domain.Enums;
using BookMyCab.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookMyCab.Web.Controllers.Admin;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[Route("Admin/[controller]/[action]")]
public class PackagesController(IAdminService adminService, IUnitOfWork uow) : Controller
{
    [Route("~/Admin/Packages")]
    public async Task<IActionResult> Index()
    {
        var packages = await uow.RentalPackages.Query()
            .AsNoTracking()
            .Include(r => r.CabType)
            .ToListAsync();
        return View(packages);
    }

    [HttpGet]
    public async Task<IActionResult> Upsert(int? id)
    {
        var vm = new RentalPackageViewModel
        {
            CabTypes = await uow.CabTypes.FindAllAsync(c => c.IsActive)
        };
        if (id == null) return View(vm);

        var pkg = await uow.RentalPackages.GetByIdAsync(id.Value);
        if (pkg == null) return NotFound();

        vm.Id = pkg.Id; vm.Name = pkg.Name; vm.CabTypeId = pkg.CabTypeId;
        vm.PackageType = pkg.PackageType; vm.Duration = pkg.Duration;
        vm.IncludedKm = pkg.IncludedKm; vm.Price = pkg.Price;
        vm.ExtraKmRate = pkg.ExtraKmRate; vm.ExtraHourRate = pkg.ExtraHourRate; vm.IsActive = pkg.IsActive;
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Upsert(RentalPackageViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.CabTypes = await uow.CabTypes.FindAllAsync(c => c.IsActive);
            return View(model);
        }
        var entity = new RentalPackage
        {
            Id = model.Id, Name = model.Name, CabTypeId = model.CabTypeId,
            PackageType = model.PackageType, Duration = model.Duration,
            IncludedKm = model.IncludedKm, Price = model.Price,
            ExtraKmRate = model.ExtraKmRate, ExtraHourRate = model.ExtraHourRate, IsActive = model.IsActive
        };
        var (success, message) = await adminService.UpsertRentalPackageAsync(entity);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, message) = await adminService.DeleteRentalPackageAsync(id);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }
}

