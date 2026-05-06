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
public class BookingController(IBookingService bookingService, IUnitOfWork uow) : Controller
{
    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Index(string? status = null)
    {
        var bookings = await bookingService.GetCustomerBookingsAsync(CurrentUserId);
        if (!string.IsNullOrEmpty(status) && Enum.TryParse<BookingStatus>(status, out var parsed))
            bookings = bookings.Where(b => b.Status == parsed);
        ViewBag.Status = status;
        return View(bookings);
    }

    [HttpGet]
    public async Task<IActionResult> Create(BookingType type = BookingType.OneWay,
        string? pickup = null, string? drop = null, string? datetime = null, string? coupon = null)
    {
        var vm = new BookingCreateViewModel
        {
            BookingType = type,
            CabTypes = await uow.CabTypes.FindAllAsync(c => c.IsActive),
            RentalPackages = await uow.RentalPackages.FindAllAsync(r => r.IsActive),
            ScheduledAt = DateTime.TryParse(datetime, out var dt) ? dt : DateTime.Now.AddMinutes(30),
            PickupAddress = pickup ?? string.Empty,
            DropAddress = drop,
            CouponCode = coupon?.ToUpper()
        };
        if (!string.IsNullOrEmpty(coupon))
            ViewBag.AutoApplyCoupon = coupon.ToUpper();
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BookingCreateViewModel model)
    {
        if (!model.CabTypeIds.Any())
            ModelState.AddModelError("CabTypeIds", "Please select at least one cab type.");

        if (!ModelState.IsValid)
        {
            model.CabTypes = await uow.CabTypes.FindAllAsync(c => c.IsActive);
            model.RentalPackages = await uow.RentalPackages.FindAllAsync(r => r.IsActive);
            return View(model);
        }

        decimal discount = 0;
        int? couponId = null;
        if (!string.IsNullOrEmpty(model.CouponCode))
        {
            var (ok, _, disc) = await bookingService.ApplyCouponAsync(model.CouponCode, model.EstimatedFare);
            if (ok)
            {
                discount = disc;
                var coupon = await uow.Coupons.Query()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Code == model.CouponCode.ToUpper());
                couponId = coupon?.Id;
            }
        }

        var acNote = model.IsAcRequired ? "AC vehicle requested." : "Non-AC vehicle acceptable.";
        var specialInstructions = string.IsNullOrWhiteSpace(model.SpecialInstructions)
            ? acNote
            : $"{acNote} {model.SpecialInstructions.Trim()}";

        int createdCount = 0;
        int firstId = 0;
        string? firstNumber = null;

        // Assign a shared group ID when the customer books multiple cab types at once
        Guid? groupId = model.CabTypeIds.Count > 1 ? Guid.NewGuid() : null;

        // Apply coupon discount only to the first booking; split evenly across all
        int total = model.CabTypeIds.Count;
        for (int i = 0; i < total; i++)
        {
            var cabTypeId = model.CabTypeIds[i];
            var fare = await bookingService.EstimateFareAsync(cabTypeId, model.EstimatedDistanceKm ?? 0, model.RentalPackageId);
            bool isAc = model.RentalPackageId.HasValue
                ? model.IsAcRequired
                : (i < model.CabAcFlags.Count ? model.CabAcFlags[i] : false);
            if (isAc)
                fare = Math.Round(fare * 1.10m, 2);
            var perDiscount = i == 0 ? discount : 0m;
            var perCouponId = i == 0 ? couponId : null;
            var subtotal = fare - perDiscount;
            var taxAmount = Math.Round(subtotal * 0.05m, 2);

            var booking = new Booking
            {
                GroupBookingId = groupId,
                CustomerId = CurrentUserId,
                CabTypeId = cabTypeId,
                RentalPackageId = model.RentalPackageId,
                CouponId = perCouponId,
                BookingType = model.BookingType,
                IsAcRequired = isAc,
                PickupAddress = model.PickupAddress,
                PickupLatitude = model.PickupLatitude,
                PickupLongitude = model.PickupLongitude,
                DropAddress = model.DropAddress,
                DropLatitude = model.DropLatitude,
                DropLongitude = model.DropLongitude,
                ScheduledAt = model.ScheduledAt,
                PassengerCount = model.PassengerCount,
                SpecialInstructions = specialInstructions,
                EstimatedDistanceKm = model.EstimatedDistanceKm,
                EstimatedFare = fare,
                DiscountAmount = perDiscount,
                TaxAmount = taxAmount,
                FinalFare = subtotal + taxAmount,
                PassengerName = string.IsNullOrWhiteSpace(model.PassengerName) ? null : model.PassengerName.Trim(),
                PassengerMobile = string.IsNullOrWhiteSpace(model.PassengerMobile) ? null : model.PassengerMobile.Trim(),
                PassengerEmail = string.IsNullOrWhiteSpace(model.PassengerEmail) ? null : model.PassengerEmail.Trim()
            };

            var (success, message, created) = await bookingService.CreateBookingAsync(booking);
            if (!success)
            {
                TempData["Error"] = message;
                model.CabTypes = await uow.CabTypes.FindAllAsync(c => c.IsActive);
                model.RentalPackages = await uow.RentalPackages.FindAllAsync(r => r.IsActive);
                return View(model);
            }

            await bookingService.CreatePaymentAsync(created!.Id, model.PaymentMethod);
            createdCount++;
            if (firstId == 0) { firstId = created.Id; firstNumber = created.BookingNumber; }
        }

        if (createdCount == 1)
        {
            TempData["Success"] = $"Booking #{firstNumber} placed successfully!";
            return RedirectToAction(nameof(Details), new { id = firstId });
        }

        TempData["Success"] = $"{createdCount} bookings placed successfully!";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(int id)
    {
        var booking = await bookingService.GetBookingByIdAsync(id);
        if (booking == null) return NotFound();
        if (booking.CustomerId != CurrentUserId && !User.IsInRole("Admin"))
            return Forbid();
        var existingDispute = await uow.Disputes.FindAsync(d => d.BookingId == id && d.RaisedByUserId == CurrentUserId);
        ViewBag.HasDispute = existingDispute != null;
        return View(booking);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RaiseDispute(int bookingId, string subject, string description)
    {
        var booking = await bookingService.GetBookingByIdAsync(bookingId);
        if (booking == null || booking.CustomerId != CurrentUserId)
            return NotFound();

        var existing = await uow.Disputes.FindAsync(d => d.BookingId == bookingId && d.RaisedByUserId == CurrentUserId);
        if (existing != null)
        {
            TempData["Error"] = "A dispute has already been raised for this booking.";
            return RedirectToAction(nameof(Details), new { id = bookingId });
        }

        var dispute = new Dispute
        {
            BookingId = bookingId,
            RaisedByUserId = CurrentUserId,
            Subject = subject.Trim(),
            Description = description.Trim(),
            Status = DisputeStatus.Open,
            CreatedAt = DateTime.UtcNow
        };
        await uow.Disputes.AddAsync(dispute);
        await uow.SaveChangesAsync();
        TempData["Success"] = "Dispute raised successfully. Our team will review it within 24 hours.";
        return RedirectToAction(nameof(Details), new { id = bookingId });
    }

    [HttpGet]
    public async Task<IActionResult> Cancel(int id)
    {
        var booking = await bookingService.GetBookingByIdAsync(id);
        if (booking == null || booking.CustomerId != CurrentUserId) return NotFound();
        return View(new CancelBookingViewModel { BookingId = id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(CancelBookingViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var (success, message) = await bookingService.CancelBookingAsync(model.BookingId, CurrentUserId, model.Reason);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Review(int id)
    {
        var booking = await bookingService.GetBookingByIdAsync(id);
        if (booking == null || booking.CustomerId != CurrentUserId) return NotFound();
        if (booking.Status != BookingStatus.Completed || booking.Review != null)
        {
            TempData["Error"] = "Review not available for this booking.";
            return RedirectToAction(nameof(Index));
        }
        return View(new ReviewViewModel { BookingId = id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(ReviewViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var (success, message) = await bookingService.SubmitReviewAsync(model.BookingId, CurrentUserId, model.Rating, model.Comment);
        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Details), new { id = model.BookingId });
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Track(string? bookingNumber = null)
    {
        if (string.IsNullOrWhiteSpace(bookingNumber))
            return View((BookMyCab.Domain.Entities.Booking?)null);

        var booking = await bookingService.GetBookingByNumberAsync(bookingNumber.Trim().ToUpper());
        if (booking == null)
            TempData["Error"] = $"No booking found with number '{bookingNumber}'.";
        return View(booking);
    }

    [HttpGet]
    public async Task<IActionResult> Invoice(int id)
    {
        var booking = await bookingService.GetBookingByIdAsync(id);
        if (booking == null || booking.CustomerId != CurrentUserId && !User.IsInRole("Admin"))
            return NotFound();
        return View(booking);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DownloadInvoice(int id,
        [FromServices] BookMyCab.Application.Interfaces.IPdfService pdfService)
    {
        var booking = await bookingService.GetBookingByIdAsync(id);
        if (booking == null || booking.CustomerId != CurrentUserId && !User.IsInRole("Admin"))
            return NotFound();

        var pdf = pdfService.GenerateInvoice(booking);
        return File(pdf, "application/pdf", $"Invoice-{booking.BookingNumber}.pdf");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyCoupon([FromBody] ApplyCouponRequest req)
    {
        var (success, message, discount) = await bookingService.ApplyCouponAsync(req.Code, req.Amount, CurrentUserId);
        return Json(new { success, message, discount });
    }

    [HttpGet]
    public async Task<IActionResult> EstimateFare(int cabTypeId, double distanceKm, int? rentalPackageId)
    {
        var fare = await bookingService.EstimateFareAsync(cabTypeId, distanceKm, rentalPackageId);
        var tax = Math.Round(fare * 0.05m, 2);
        return Json(new { fare, tax, total = fare + tax });
    }
}

public record ApplyCouponRequest(string Code, decimal Amount);
