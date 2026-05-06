using BookMyCab.Application.Interfaces;
using BookMyCab.Domain.Entities;
using BookMyCab.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookMyCab.Web.Controllers.Admin;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[Route("Admin/[controller]/[action]")]
public class CouponsController(IAdminService adminService, IUnitOfWork uow) : Controller
{
    [Route("~/Admin/Coupons")]
    public async Task<IActionResult> Index()
    {
        var coupons = await uow.Coupons.GetAllAsync();
        return View(coupons);
    }

    [HttpGet]
    public async Task<IActionResult> Upsert(int? id)
    {
        if (id == null) return View(new CouponViewModel());
        var c = await uow.Coupons.GetByIdAsync(id.Value);
        if (c == null) return NotFound();
        return View(new CouponViewModel
        {
            Id = c.Id, Code = c.Code, Description = c.Description,
            IsPercentage = c.IsPercentage, DiscountValue = c.DiscountValue,
            MaxDiscountAmount = c.MaxDiscountAmount, MinOrderAmount = c.MinOrderAmount,
            UsageLimit = c.UsageLimit, ValidFrom = c.ValidFrom, ValidTo = c.ValidTo, IsActive = c.IsActive
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Upsert(CouponViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var entity = new Coupon
        {
            Id = model.Id, Code = model.Code, Description = model.Description,
            IsPercentage = model.IsPercentage, DiscountValue = model.DiscountValue,
            MaxDiscountAmount = model.MaxDiscountAmount, MinOrderAmount = model.MinOrderAmount,
            UsageLimit = model.UsageLimit, ValidFrom = model.ValidFrom, ValidTo = model.ValidTo, IsActive = model.IsActive
        };
        var (success, message) = await adminService.UpsertCouponAsync(entity);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, message) = await adminService.DeleteCouponAsync(id);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }
}

