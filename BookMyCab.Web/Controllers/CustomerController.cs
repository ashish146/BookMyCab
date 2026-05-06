using System.Security.Claims;
using BookMyCab.Application.Interfaces;
using BookMyCab.Domain.Entities;
using BookMyCab.Domain.Enums;
using BookMyCab.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookMyCab.Web.Controllers;

[Area("Customer")]
[Authorize(Roles = "Customer")]
[Route("Customer/[action]")]
public class CustomerController(IUnitOfWork uow) : Controller
{
    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Dashboard()
    {
        var userId = CurrentUserId;
        var user = await uow.Users.GetByIdAsync(userId);
        if (user is null) return NotFound();

        var allBookings = (await uow.Bookings.Query()
            .Include(b => b.CabType)
            .Include(b => b.Driver).ThenInclude(d => d!.User)
            .Where(b => b.CustomerId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync());

        var completed = allBookings.Where(b => b.Status == BookingStatus.Completed).ToList();
        var active = allBookings.Where(b => b.Status is BookingStatus.Pending or BookingStatus.Confirmed
            or BookingStatus.DriverAssigned or BookingStatus.OnTrip).ToList();

        var reviews = await uow.Reviews.Query()
            .Where(r => r.Booking.CustomerId == userId)
            .ToListAsync();

        var vm = new CustomerDashboardViewModel
        {
            FullName = user.FullName,
            Email = user.Email,
            Phone = user.Phone,
            ProfilePhotoPath = user.ProfilePhotoPath,
            MemberSince = user.CreatedAt,
            TotalRides = allBookings.Count,
            CompletedRides = completed.Count,
            ActiveRides = active.Count,
            CancelledRides = allBookings.Count(b => b.Status == BookingStatus.Cancelled),
            TotalSpend = completed.Sum(b => b.FinalFare ?? b.EstimatedFare),
            TotalDistanceKm = completed.Sum(b => b.ActualDistanceKm ?? b.EstimatedDistanceKm ?? 0),
            AverageRating = reviews.Any() ? reviews.Average(r => (double)r.Rating) : null,
            RecentBookings = allBookings.Take(5).ToList(),
            UpcomingBookings = active.OrderBy(b => b.ScheduledAt).Take(3).ToList()
        };

        return View(vm);
    }

    public async Task<IActionResult> Rides(string? status = null, string? search = null)
    {
        var userId = CurrentUserId;
        var baseQuery = uow.Bookings.Query()
            .Include(b => b.CabType)
            .Include(b => b.Driver).ThenInclude(d => d!.User)
            .Include(b => b.Review)
            .Where(b => b.CustomerId == userId);

        var allBookings = await baseQuery.ToListAsync();
        ViewBag.StatusCounts = Enum.GetValues<BookingStatus>()
            .ToDictionary(s => s.ToString(), s => allBookings.Count(b => b.Status == s));
        ViewBag.TotalCount = allBookings.Count;

        IEnumerable<Booking> filtered = allBookings;
        if (!string.IsNullOrEmpty(status) && Enum.TryParse<BookingStatus>(status, out var parsed))
            filtered = filtered.Where(b => b.Status == parsed);

        if (!string.IsNullOrEmpty(search))
            filtered = filtered.Where(b => b.BookingNumber.Contains(search)
                || b.PickupAddress.Contains(search)
                || (b.DropAddress != null && b.DropAddress.Contains(search)));

        ViewBag.Status = status;
        ViewBag.Search = search;
        return View(filtered.OrderByDescending(b => b.CreatedAt).ToList());
    }

    public async Task<IActionResult> SavedAddresses()
    {
        var addresses = await uow.SavedAddresses.FindAllAsync(a => a.UserId == CurrentUserId);
        var vm = new SavedAddressListViewModel
        {
            Addresses = addresses.OrderBy(a => a.Label).ToList()
        };
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SavedAddresses(SavedAddressListViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Addresses = (await uow.SavedAddresses.FindAllAsync(a => a.UserId == CurrentUserId))
                .OrderBy(a => a.Label).ToList();
            return View(model);
        }

        var address = new SavedAddress
        {
            UserId = CurrentUserId,
            Label = model.Form.Label,
            AddressLine = model.Form.AddressLine,
            Latitude = model.Form.Latitude,
            Longitude = model.Form.Longitude,
            CreatedAt = DateTime.UtcNow
        };

        await uow.SavedAddresses.AddAsync(address);
        await uow.SaveChangesAsync();
        TempData["Success"] = "Address saved successfully.";
        return RedirectToAction(nameof(SavedAddresses));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAddress(int id)
    {
        var address = await uow.SavedAddresses.GetByIdAsync(id);
        if (address is null || address.UserId != CurrentUserId)
            return NotFound();

        uow.SavedAddresses.Remove(address);
        await uow.SaveChangesAsync();
        TempData["Success"] = "Address removed.";
        return RedirectToAction(nameof(SavedAddresses));
    }

    public async Task<IActionResult> TrackRide(string? bookingNumber = null)
    {
        var userId = CurrentUserId;

        // Active rides shown by default
        var active = await uow.Bookings.Query()
            .Include(b => b.CabType)
            .Include(b => b.Driver).ThenInclude(d => d!.User)
            .Include(b => b.Driver!.Vehicle)
            .Include(b => b.StatusHistory)
            .Where(b => b.CustomerId == userId &&
                        (b.Status == BookingStatus.Pending ||
                         b.Status == BookingStatus.Confirmed ||
                         b.Status == BookingStatus.DriverAssigned ||
                         b.Status == BookingStatus.OnTrip))
            .OrderByDescending(b => b.ScheduledAt)
            .ToListAsync();

        // If a booking number was provided, also load that specific booking
        BookMyCab.Domain.Entities.Booking? searched = null;
        if (!string.IsNullOrWhiteSpace(bookingNumber))
        {
            searched = await uow.Bookings.Query()
                .Include(b => b.CabType)
                .Include(b => b.Driver).ThenInclude(d => d!.User)
                .Include(b => b.Driver!.Vehicle)
                .Include(b => b.StatusHistory)
                .Include(b => b.Review)
                .FirstOrDefaultAsync(b => b.CustomerId == userId &&
                                          b.BookingNumber == bookingNumber.Trim().ToUpper());
            if (searched == null)
                TempData["Error"] = $"No booking found with number '{bookingNumber}'.";
        }

        ViewBag.ActiveRides = active;
        ViewBag.SearchedBooking = searched;
        ViewBag.BookingNumber = bookingNumber;
        return View();
    }

    public async Task<IActionResult> Details()
    {
        var user = await uow.Users.GetByIdAsync(CurrentUserId);
        if (user is null) return NotFound();

        var bookings = await uow.Bookings.FindAllAsync(b => b.CustomerId == CurrentUserId);
        var completed = bookings.Where(b => b.Status == BookingStatus.Completed).ToList();

        var vm = new CustomerDetailsViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Phone = user.Phone,
            ProfilePhotoPath = user.ProfilePhotoPath,
            MemberSince = user.CreatedAt,
            IsActive = user.IsActive,
            TotalRides = bookings.Count(),
            CompletedRides = completed.Count,
            TotalSpend = completed.Sum(b => b.FinalFare ?? b.EstimatedFare)
        };

        return View(vm);
    }
}
