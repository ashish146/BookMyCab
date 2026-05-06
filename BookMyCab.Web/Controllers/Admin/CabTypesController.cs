using AutoMapper;
using BookMyCab.Application.Interfaces;
using BookMyCab.Domain.Entities;
using BookMyCab.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookMyCab.Web.Controllers.Admin;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[Route("Admin/[controller]/[action]")]
public class CabTypesController(IAdminService adminService, IUnitOfWork uow) : Controller
{
    [Route("~/Admin/CabTypes")]
    public async Task<IActionResult> Index()
    {
        var cabTypes = await uow.CabTypes.GetAllAsync();
        return View(cabTypes);
    }

    [HttpGet]
    public async Task<IActionResult> Upsert(int? id)
    {
        if (id == null) return View(new CabTypeViewModel());
        var ct = await uow.CabTypes.GetByIdAsync(id.Value);
        if (ct == null) return NotFound();
        return View(new CabTypeViewModel
        {
            Id = ct.Id, Name = ct.Name, Description = ct.Description, Capacity = ct.Capacity,
            BaseFare = ct.BaseFare, PerKmRate = ct.PerKmRate, PerMinuteRate = ct.PerMinuteRate,
            MinimumFare = ct.MinimumFare, NightSurchargePercent = ct.NightSurchargePercent,
            WaitingChargePerMinute = ct.WaitingChargePerMinute, IconClass = ct.IconClass,
            IsAC = ct.IsAC, HasWifi = ct.HasWifi, HasCharging = ct.HasCharging, HasMusic = ct.HasMusic,
            HasAirbags = ct.HasAirbags, HasGPS = ct.HasGPS, HasFirstAid = ct.HasFirstAid,
            HasBottledWater = ct.HasBottledWater, HasTissueBox = ct.HasTissueBox,
            HasLuggage = ct.HasLuggage, HasSunshade = ct.HasSunshade, HasCashlessPayment = ct.HasCashlessPayment,
            AllowsPets = ct.AllowsPets, IsActive = ct.IsActive
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Upsert(CabTypeViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var entity = new CabType
        {
            Id = model.Id, Name = model.Name, Description = model.Description, Capacity = model.Capacity,
            BaseFare = model.BaseFare, PerKmRate = model.PerKmRate, PerMinuteRate = model.PerMinuteRate,
            MinimumFare = model.MinimumFare, NightSurchargePercent = model.NightSurchargePercent,
            WaitingChargePerMinute = model.WaitingChargePerMinute, IconClass = model.IconClass,
            IsAC = model.IsAC, HasWifi = model.HasWifi, HasCharging = model.HasCharging, HasMusic = model.HasMusic,
            HasAirbags = model.HasAirbags, HasGPS = model.HasGPS, HasFirstAid = model.HasFirstAid,
            HasBottledWater = model.HasBottledWater, HasTissueBox = model.HasTissueBox,
            HasLuggage = model.HasLuggage, HasSunshade = model.HasSunshade, HasCashlessPayment = model.HasCashlessPayment,
            AllowsPets = model.AllowsPets, IsActive = model.IsActive
        };
        var (success, message) = await adminService.UpsertCabTypeAsync(entity);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, message) = await adminService.DeleteCabTypeAsync(id);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }
}

