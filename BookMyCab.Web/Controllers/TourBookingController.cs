using System.Security.Claims;
using BookMyCab.Application.Interfaces;
using BookMyCab.Domain.Entities;
using BookMyCab.Domain.Enums;
using BookMyCab.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookMyCab.Web.Controllers;

[Authorize(Roles = "Customer,Admin")]
public class TourBookingController(IBookingService bookingService, IUnitOfWork uow) : Controller
{
    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> Create(int tourPackageId)
    {
        var pkg = await uow.TourPackages.GetByIdAsync(tourPackageId);
        if (pkg == null || !pkg.IsActive) return NotFound();

        var cabTypes = (await uow.CabTypes.FindAllAsync(c => c.IsActive))
            .OrderBy(c => c.MinimumFare).ToList();

        // Default to first cab type that fits passenger count
        var defaultCab = cabTypes.FirstOrDefault(c => c.Capacity >= 2) ?? cabTypes.First();

        return View(new TourBookingViewModel
        {
            TourPackageId = tourPackageId,
            TourPackage = pkg,
            CabTypes = cabTypes,
            CabTypeId = defaultCab.Id,
            EstimatedFare = pkg.BasePrice,
            PassengerCount = 2,
            ScheduledAt = DateTime.Now.AddDays(1).Date.AddHours(7)
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TourBookingViewModel model)
    {
        var pkg = await uow.TourPackages.GetByIdAsync(model.TourPackageId);
        if (pkg == null) return NotFound();

        model.TourPackage = pkg;
        model.CabTypes = (await uow.CabTypes.FindAllAsync(c => c.IsActive)).OrderBy(c => c.MinimumFare);

        if (!ModelState.IsValid)
        {
            var cab = await uow.CabTypes.GetByIdAsync(model.CabTypeId);
            decimal m = cab?.Capacity switch { <= 4 => 1.0m, <= 7 => 1.3m, _ => 1.7m };
            model.EstimatedFare = Math.Round(pkg.BasePrice * m, 0);
            return View(model);
        }

        // Resolve fare with optional coupon
        var selectedCab = await uow.CabTypes.GetByIdAsync(model.CabTypeId);
        decimal multiplier = selectedCab?.Capacity switch
        {
            <= 4 => 1.0m,
            <= 7 => 1.3m,
            _ => 1.7m
        };
        decimal fare = Math.Round(pkg.BasePrice * multiplier, 0);
        decimal discount = 0;
        int? couponId = null;

        if (!string.IsNullOrWhiteSpace(model.CouponCode))
        {
            var (ok, _, disc) = await bookingService.ApplyCouponAsync(model.CouponCode, fare);
            if (ok)
            {
                discount = disc;
                var coupon = await uow.Coupons.Query().AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Code == model.CouponCode.ToUpper());
                couponId = coupon?.Id;
            }
            else
            {
                ModelState.AddModelError(nameof(model.CouponCode), "Invalid or expired coupon code.");
                model.EstimatedFare = fare;
                return View(model);
            }
        }

        var tourDestination = string.Join(", ", pkg.CoveredPlaces
            .Split('|', StringSplitOptions.RemoveEmptyEntries));

        var tourSubtotal = fare - discount;
        var tourTax = Math.Round(tourSubtotal * 0.05m, 2);

        var booking = new Booking
        {
            CustomerId = CurrentUserId,
            CabTypeId = model.CabTypeId,
            CouponId = couponId,
            BookingType = BookingType.OneWay,
            PickupAddress = model.PickupAddress,
            DropAddress = tourDestination,
            ScheduledAt = model.ScheduledAt,
            PassengerCount = model.PassengerCount,
            SpecialInstructions = $"[TOUR] {pkg.Name}" +
                (string.IsNullOrWhiteSpace(model.SpecialRequests) ? "" : $" — {model.SpecialRequests}"),
            EstimatedFare = fare,
            DiscountAmount = discount,
            TaxAmount = tourTax,
            FinalFare = tourSubtotal + tourTax
        };

        var (success, message, created) = await bookingService.CreateBookingAsync(booking);
        if (!success)
        {
            TempData["Error"] = message;
            model.EstimatedFare = fare;
            return View(model);
        }

        await bookingService.CreatePaymentAsync(created!.Id, model.PaymentMethod);
        TempData["Success"] = $"Tour booking #{created.BookingNumber} confirmed!";
        return RedirectToAction("Details", "Booking", new { id = created.Id });
    }

    // AJAX: recalculate fare when cab type changes
    [HttpGet]
    public async Task<IActionResult> GetFare(int tourPackageId, int cabTypeId)
    {
        var pkg = await uow.TourPackages.GetByIdAsync(tourPackageId);
        var cab = await uow.CabTypes.GetByIdAsync(cabTypeId);
        if (pkg == null || cab == null) return BadRequest();

        // Larger vehicles cost more — apply a simple multiplier on top of base price
        decimal multiplier = cab.Capacity switch
        {
            <= 4 => 1.0m,
            <= 7 => 1.3m,
            _ => 1.7m
        };
        var fare = Math.Round(pkg.BasePrice * multiplier, 0);
        return Json(new { fare });
    }
}
