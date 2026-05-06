using BookMyCab.Application.Interfaces;
using BookMyCab.Domain.Entities;
using BookMyCab.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace BookMyCab.Application.Services;

public class AdminService(IUnitOfWork uow) : IAdminService
{
    public async Task<object> GetDashboardKpisAsync()
    {
        var today = DateTime.UtcNow.Date;
        var totalBookings = await uow.Bookings.Query().CountAsync();
        var todayBookings = await uow.Bookings.Query().CountAsync(b => b.CreatedAt.Date == today);
        var activeDrivers = await uow.Drivers.Query()
            .CountAsync(d => d.Status == DriverStatus.Approved && d.OnlineStatus == OnlineStatus.Online);
        var pendingApprovals = await uow.Drivers.Query().CountAsync(d => d.Status == DriverStatus.Pending);
        var totalRevenue = await uow.Payments.Query()
            .Where(p => p.Status == PaymentStatus.Paid)
            .SumAsync(p => p.Amount);
        var todayRevenue = await uow.Payments.Query()
            .Where(p => p.Status == PaymentStatus.Paid && p.PaidAt.HasValue && p.PaidAt.Value.Date == today)
            .SumAsync(p => p.Amount);

        var last7Days = Enumerable.Range(0, 7)
            .Select(i => today.AddDays(-i))
            .OrderBy(d => d)
            .ToList();

        var bookingChart = await uow.Bookings.Query()
            .AsNoTracking()
            .Where(b => b.CreatedAt.Date >= today.AddDays(-6))
            .GroupBy(b => b.CreatedAt.Date)
            .Select(g => new { Date = g.Key, Count = g.Count() })
            .ToListAsync();

        return new
        {
            TotalBookings = totalBookings,
            TodayBookings = todayBookings,
            ActiveDrivers = activeDrivers,
            PendingApprovals = pendingApprovals,
            TotalRevenue = totalRevenue,
            TodayRevenue = todayRevenue,
            BookingChartLabels = last7Days.Select(d => d.ToString("MMM dd")),
            BookingChartData = last7Days.Select(d => bookingChart.FirstOrDefault(c => c.Date == d)?.Count ?? 0)
        };
    }

    public async Task<IEnumerable<User>> GetAllUsersAsync() =>
        await uow.Users.Query()
            .AsNoTracking()
            .OrderByDescending(u => u.CreatedAt)
            .ToListAsync();

    public async Task<(bool Success, string Message)> ToggleUserActiveAsync(int userId)
    {
        var user = await uow.Users.GetByIdAsync(userId);
        if (user == null) return (false, "User not found.");
        user.IsActive = !user.IsActive;
        user.UpdatedAt = DateTime.UtcNow;
        uow.Users.Update(user);
        await uow.SaveChangesAsync();
        return (true, user.IsActive ? "User activated." : "User deactivated.");
    }

    public async Task<(bool Success, string Message)> UpsertCabTypeAsync(CabType cabType)
    {
        if (cabType.Id == 0)
        {
            await uow.CabTypes.AddAsync(cabType);
        }
        else
        {
            var existing = await uow.CabTypes.GetByIdAsync(cabType.Id);
            if (existing == null) return (false, "Cab type not found.");
            existing.Name = cabType.Name;
            existing.Description = cabType.Description;
            existing.Capacity = cabType.Capacity;
            existing.BaseFare = cabType.BaseFare;
            existing.PerKmRate = cabType.PerKmRate;
            existing.PerMinuteRate = cabType.PerMinuteRate;
            existing.MinimumFare = cabType.MinimumFare;
            existing.IconClass = cabType.IconClass;
            existing.NightSurchargePercent = cabType.NightSurchargePercent;
            existing.WaitingChargePerMinute = cabType.WaitingChargePerMinute;
            existing.IsAC = cabType.IsAC;
            existing.HasWifi = cabType.HasWifi;
            existing.HasCharging = cabType.HasCharging;
            existing.HasMusic = cabType.HasMusic;
            existing.HasAirbags = cabType.HasAirbags;
            existing.HasGPS = cabType.HasGPS;
            existing.HasFirstAid = cabType.HasFirstAid;
            existing.HasBottledWater = cabType.HasBottledWater;
            existing.HasTissueBox = cabType.HasTissueBox;
            existing.HasLuggage = cabType.HasLuggage;
            existing.HasSunshade = cabType.HasSunshade;
            existing.HasCashlessPayment = cabType.HasCashlessPayment;
            existing.AllowsPets = cabType.AllowsPets;
            existing.IsActive = cabType.IsActive;
            uow.CabTypes.Update(existing);
        }
        await uow.SaveChangesAsync();
        return (true, "Cab type saved.");
    }

    public async Task<(bool Success, string Message)> DeleteCabTypeAsync(int id)
    {
        var entity = await uow.CabTypes.GetByIdAsync(id);
        if (entity == null) return (false, "Not found.");
        uow.CabTypes.Remove(entity);
        await uow.SaveChangesAsync();
        return (true, "Cab type deleted.");
    }

    public async Task<(bool Success, string Message)> UpsertRentalPackageAsync(RentalPackage pkg)
    {
        if (pkg.Id == 0)
        {
            await uow.RentalPackages.AddAsync(pkg);
        }
        else
        {
            var existing = await uow.RentalPackages.GetByIdAsync(pkg.Id);
            if (existing == null) return (false, "Package not found.");
            existing.Name = pkg.Name;
            existing.CabTypeId = pkg.CabTypeId;
            existing.PackageType = pkg.PackageType;
            existing.Duration = pkg.Duration;
            existing.IncludedKm = pkg.IncludedKm;
            existing.Price = pkg.Price;
            existing.ExtraKmRate = pkg.ExtraKmRate;
            existing.ExtraHourRate = pkg.ExtraHourRate;
            existing.IsActive = pkg.IsActive;
            uow.RentalPackages.Update(existing);
        }
        await uow.SaveChangesAsync();
        return (true, "Package saved.");
    }

    public async Task<(bool Success, string Message)> DeleteRentalPackageAsync(int id)
    {
        var entity = await uow.RentalPackages.GetByIdAsync(id);
        if (entity == null) return (false, "Not found.");
        uow.RentalPackages.Remove(entity);
        await uow.SaveChangesAsync();
        return (true, "Package deleted.");
    }

    public async Task<(bool Success, string Message)> UpsertCouponAsync(Coupon coupon)
    {
        if (coupon.ValidFrom >= coupon.ValidTo)
            return (false, "Valid From date must be earlier than Valid To date.");

        if (coupon.Id == 0)
        {
            coupon.Code = coupon.Code.ToUpper();
            await uow.Coupons.AddAsync(coupon);
        }
        else
        {
            var existing = await uow.Coupons.GetByIdAsync(coupon.Id);
            if (existing == null) return (false, "Coupon not found.");
            existing.Code = coupon.Code.ToUpper();
            existing.Description = coupon.Description;
            existing.IsPercentage = coupon.IsPercentage;
            existing.DiscountValue = coupon.DiscountValue;
            existing.MaxDiscountAmount = coupon.MaxDiscountAmount;
            existing.MinOrderAmount = coupon.MinOrderAmount;
            existing.UsageLimit = coupon.UsageLimit;
            existing.ValidFrom = coupon.ValidFrom;
            existing.ValidTo = coupon.ValidTo;
            existing.IsActive = coupon.IsActive;
            uow.Coupons.Update(existing);
        }
        await uow.SaveChangesAsync();
        return (true, "Coupon saved.");
    }

    public async Task<(bool Success, string Message)> DeleteCouponAsync(int id)
    {
        var entity = await uow.Coupons.GetByIdAsync(id);
        if (entity == null) return (false, "Not found.");
        uow.Coupons.Remove(entity);
        await uow.SaveChangesAsync();
        return (true, "Coupon deleted.");
    }

    public async Task<IEnumerable<object>> GetRevenueReportAsync(DateTime from, DateTime to)
    {
        return await uow.Payments.Query()
            .AsNoTracking()
            .Where(p => p.Status == PaymentStatus.Paid
                && p.PaidAt.HasValue
                && p.PaidAt.Value.Date >= from.Date
                && p.PaidAt.Value.Date <= to.Date)
            .Include(p => p.Booking).ThenInclude(b => b.Customer)
            .Include(p => p.Booking).ThenInclude(b => b.CabType)
            .OrderByDescending(p => p.PaidAt)
            .Select(p => (object)new
            {
                Date = p.PaidAt!.Value.ToString("yyyy-MM-dd"),
                BookingNo = p.Booking.BookingNumber,
                Customer = p.Booking.Customer.FullName,
                CabType = p.Booking.CabType.Name,
                Amount = p.Amount,
                Method = p.Method.ToString()
            })
            .ToListAsync();
    }

    public async Task<IEnumerable<object>> GetDriverPerformanceReportAsync(DateTime from, DateTime to)
    {
        return await uow.Drivers.Query()
            .AsNoTracking()
            .Include(d => d.User)
            .Include(d => d.Bookings)
            .Where(d => d.Status == DriverStatus.Approved)
            .Select(d => (object)new
            {
                DriverName = d.User.FullName,
                Email = d.User.Email,
                Rating = d.Rating,
                TotalTrips = d.Bookings.Count(b => b.Status == BookingStatus.Completed
                    && b.CompletedAt.HasValue
                    && b.CompletedAt.Value.Date >= from.Date
                    && b.CompletedAt.Value.Date <= to.Date),
                TotalEarnings = d.TotalEarnings,
                OnlineStatus = d.OnlineStatus.ToString()
            })
            .ToListAsync();
    }

    public async Task<(bool Success, string Message)> UpsertTourPackageAsync(TourPackage pkg)
    {
        if (pkg.Id == 0)
        {
            await uow.TourPackages.AddAsync(pkg);
        }
        else
        {
            var existing = await uow.TourPackages.GetByIdAsync(pkg.Id);
            if (existing == null) return (false, "Tour package not found.");
            existing.Name = pkg.Name;
            existing.ShortDescription = pkg.ShortDescription;
            existing.Description = pkg.Description;
            existing.Highlights = pkg.Highlights;
            existing.CoveredPlaces = pkg.CoveredPlaces;
            existing.BasePrice = pkg.BasePrice;
            existing.DurationHours = pkg.DurationHours;
            existing.MaxPassengers = pkg.MaxPassengers;
            existing.ImageUrl = pkg.ImageUrl;
            existing.IconClass = pkg.IconClass;
            existing.IsActive = pkg.IsActive;
            existing.SortOrder = pkg.SortOrder;
            uow.TourPackages.Update(existing);
        }
        await uow.SaveChangesAsync();
        return (true, "Tour package saved.");
    }

    public async Task<(bool Success, string Message)> DeleteTourPackageAsync(int id)
    {
        var entity = await uow.TourPackages.GetByIdAsync(id);
        if (entity == null) return (false, "Not found.");
        uow.TourPackages.Remove(entity);
        await uow.SaveChangesAsync();
        return (true, "Tour package deleted.");
    }

    public async Task<(bool Success, string Message)> UpsertServiceOfferingAsync(ServiceOffering svc)
    {
        if (svc.Id == 0)
        {
            await uow.ServiceOfferings.AddAsync(svc);
        }
        else
        {
            var existing = await uow.ServiceOfferings.GetByIdAsync(svc.Id);
            if (existing == null) return (false, "Service offering not found.");
            existing.Name = svc.Name;
            existing.ShortDescription = svc.ShortDescription;
            existing.Description = svc.Description;
            existing.Features = svc.Features;
            existing.IconClass = svc.IconClass;
            existing.GradientStyle = svc.GradientStyle;
            existing.IsActive = svc.IsActive;
            existing.SortOrder = svc.SortOrder;
            uow.ServiceOfferings.Update(existing);
        }
        await uow.SaveChangesAsync();
        return (true, "Service offering saved.");
    }

    public async Task<(bool Success, string Message)> DeleteServiceOfferingAsync(int id)
    {
        var entity = await uow.ServiceOfferings.GetByIdAsync(id);
        if (entity == null) return (false, "Not found.");
        uow.ServiceOfferings.Remove(entity);
        await uow.SaveChangesAsync();
        return (true, "Service offering deleted.");
    }

    // ── Feature 2: Fleet ────────────────────────────────────────────────

    public async Task<IEnumerable<Vehicle>> GetAllVehiclesAsync() =>
        await uow.Vehicles.Query()
            .AsNoTracking()
            .Include(v => v.Driver).ThenInclude(d => d.User)
            .Include(v => v.Driver).ThenInclude(d => d.Documents)
            .Include(v => v.CabType)
            .OrderByDescending(v => v.CreatedAt)
            .ToListAsync();

    public async Task<(bool Success, string Message)> UpdateVehicleExpiriesAsync(
        int vehicleId,
        DateTime? dlExpiry, DateTime? rcExpiry, DateTime? pucExpiry,
        DateTime? insuranceExpiry, DateTime? fitnessExpiry, DateTime? permitExpiry)
    {
        var vehicle = await uow.Vehicles.Query()
            .Include(v => v.Driver).ThenInclude(d => d.Documents)
            .FirstOrDefaultAsync(v => v.Id == vehicleId);
        if (vehicle == null) return (false, "Vehicle not found.");

        var expiries = new (Domain.Enums.DocumentType Type, DateTime? Expiry)[]
        {
            (Domain.Enums.DocumentType.DrivingLicense,   dlExpiry),
            (Domain.Enums.DocumentType.VehicleRC,        rcExpiry),
            (Domain.Enums.DocumentType.VehiclePUC,       pucExpiry),
            (Domain.Enums.DocumentType.VehicleInsurance, insuranceExpiry),
            (Domain.Enums.DocumentType.VehicleFitness,   fitnessExpiry),
            (Domain.Enums.DocumentType.VehiclePermit,    permitExpiry),
        };

        foreach (var (docType, expiry) in expiries)
        {
            var existing = vehicle.Driver.Documents.FirstOrDefault(d => d.DocumentType == docType);
            if (existing != null)
            {
                existing.ExpiryDate = expiry;
                uow.Documents.Update(existing);
            }
            else if (expiry.HasValue)
            {
                await uow.Documents.AddAsync(new Domain.Entities.Document
                {
                    DriverId = vehicle.DriverId,
                    DocumentType = docType,
                    FilePath = string.Empty,
                    ExpiryDate = expiry
                });
            }
        }

        await uow.SaveChangesAsync();
        return (true, "Expiry dates updated.");
    }

    // ── Feature 4: Booking map data ─────────────────────────────────────

    public async Task<IEnumerable<object>> GetBookingMapDataAsync() =>
        await uow.Bookings.Query()
            .AsNoTracking()
            .Include(b => b.Customer)
            .Include(b => b.CabType)
            .Where(b => b.PickupLatitude != 0 && b.PickupLongitude != 0)
            .OrderByDescending(b => b.CreatedAt)
            .Take(500)
            .Select(b => (object)new
            {
                b.Id,
                b.BookingNumber,
                Customer = b.Customer.FullName,
                CabType = b.CabType.Name,
                Status = b.Status.ToString(),
                PickupLat = b.PickupLatitude,
                PickupLng = b.PickupLongitude,
                DropLat = b.DropLatitude,
                DropLng = b.DropLongitude,
                PickupAddress = b.PickupAddress,
                DropAddress = b.DropAddress,
                Date = b.ScheduledAt.ToString("yyyy-MM-dd HH:mm")
            })
            .ToListAsync();

    // ── Feature 5: Coupon analytics ─────────────────────────────────────

    public async Task<IEnumerable<object>> GetCouponAnalyticsAsync() =>
        await uow.Coupons.Query()
            .AsNoTracking()
            .Include(c => c.Bookings).ThenInclude(b => b.Payment)
            .Select(c => (object)new
            {
                c.Id,
                c.Code,
                c.Description,
                DiscountType = c.IsPercentage ? $"{c.DiscountValue}%" : $"₹{c.DiscountValue}",
                c.UsageCount,
                UsageLimit = c.UsageLimit.HasValue ? c.UsageLimit.Value.ToString() : "Unlimited",
                TotalDiscount = c.Bookings.Sum(b => b.DiscountAmount ?? 0),
                TotalRevenue = c.Bookings.Where(b => b.Payment != null)
                    .Sum(b => b.Payment!.Amount),
                ValidFrom = c.ValidFrom.ToString("dd MMM yyyy"),
                ValidTo = c.ValidTo.ToString("dd MMM yyyy"),
                c.IsActive,
                IsExpired = c.ValidTo < DateTime.UtcNow
            })
            .ToListAsync();

    // ── Feature 7: Customer retention ──────────────────────────────────

    public async Task<object> GetCustomerRetentionAsync(DateTime from, DateTime to)
    {
        var bookings = await uow.Bookings.Query()
            .AsNoTracking()
            .Include(b => b.Customer)
            .Where(b => b.CreatedAt.Date >= from.Date && b.CreatedAt.Date <= to.Date)
            .Select(b => new { b.CustomerId, b.Customer.FullName, b.Customer.Email, b.CreatedAt })
            .ToListAsync();

        var allCustomers = await uow.Bookings.Query()
            .AsNoTracking()
            .Select(b => new { b.CustomerId })
            .Distinct()
            .ToListAsync();

        var allCustomerIds = allCustomers.Select(x => x.CustomerId).ToHashSet();

        var grouped = bookings
            .GroupBy(b => b.CustomerId)
            .Select(g => new
            {
                CustomerId = g.Key,
                Name = g.First().FullName,
                Email = g.First().Email,
                BookingCount = g.Count(),
                FirstBooking = g.Min(x => x.CreatedAt),
                LastBooking = g.Max(x => x.CreatedAt)
            })
            .OrderByDescending(x => x.BookingCount)
            .ToList();

        var newCustomers = grouped.Where(c => c.FirstBooking.Date >= from.Date).Count();
        var returningCustomers = grouped.Where(c => c.FirstBooking.Date < from.Date).Count();

        return new
        {
            TotalCustomers = grouped.Count,
            NewCustomers = newCustomers,
            ReturningCustomers = returningCustomers,
            RetentionRate = grouped.Count > 0
                ? Math.Round((double)returningCustomers / grouped.Count * 100, 1)
                : 0.0,
            TopCustomers = grouped.Take(20),
            BookingsByFrequency = new
            {
                Once = grouped.Count(c => c.BookingCount == 1),
                TwoToFive = grouped.Count(c => c.BookingCount >= 2 && c.BookingCount <= 5),
                SixPlus = grouped.Count(c => c.BookingCount >= 6)
            }
        };
    }

    // ── Feature 8: Review moderation ────────────────────────────────────

    public async Task<IEnumerable<Review>> GetAllReviewsAsync(bool? flaggedOnly)
    {
        var q = uow.Reviews.Query()
            .AsNoTracking()
            .Include(r => r.Customer)
            .Include(r => r.Driver).ThenInclude(d => d.User)
            .Include(r => r.Booking);

        if (flaggedOnly == true)
            return await q.Where(r => r.IsFlagged).OrderByDescending(r => r.FlaggedAt).ToListAsync();

        return await q.OrderByDescending(r => r.CreatedAt).ToListAsync();
    }

    public async Task<(bool Success, string Message)> FlagReviewAsync(int reviewId, string reason)
    {
        var r = await uow.Reviews.GetByIdAsync(reviewId);
        if (r == null) return (false, "Review not found.");
        r.IsFlagged = true;
        r.FlagReason = reason;
        r.FlaggedAt = DateTime.UtcNow;
        uow.Reviews.Update(r);
        await uow.SaveChangesAsync();
        return (true, "Review flagged.");
    }

    public async Task<(bool Success, string Message)> UnflagReviewAsync(int reviewId)
    {
        var r = await uow.Reviews.GetByIdAsync(reviewId);
        if (r == null) return (false, "Review not found.");
        r.IsFlagged = false;
        r.FlagReason = null;
        r.FlaggedAt = null;
        uow.Reviews.Update(r);
        await uow.SaveChangesAsync();
        return (true, "Review unflagged.");
    }

    public async Task<(bool Success, string Message)> DeleteReviewAsync(int reviewId)
    {
        var r = await uow.Reviews.GetByIdAsync(reviewId);
        if (r == null) return (false, "Review not found.");
        uow.Reviews.Remove(r);
        await uow.SaveChangesAsync();
        return (true, "Review deleted.");
    }

    // ── Feature 9: Dispute resolution ───────────────────────────────────

    public async Task<IEnumerable<Dispute>> GetAllDisputesAsync(string? status)
    {
        var q = uow.Disputes.Query()
            .AsNoTracking()
            .Include(d => d.Booking).ThenInclude(b => b.Customer)
            .Include(d => d.Booking).ThenInclude(b => b.Driver).ThenInclude(dr => dr!.User)
            .Include(d => d.RaisedByUser);

        if (!string.IsNullOrEmpty(status) && Enum.TryParse<DisputeStatus>(status, out var statusEnum))
            return await q.Where(d => d.Status == statusEnum).OrderByDescending(d => d.CreatedAt).ToListAsync();

        return await q.OrderByDescending(d => d.CreatedAt).ToListAsync();
    }

    public async Task<Dispute?> GetDisputeByIdAsync(int id) =>
        await uow.Disputes.Query()
            .AsNoTracking()
            .Include(d => d.Booking).ThenInclude(b => b.Customer)
            .Include(d => d.Booking).ThenInclude(b => b.Driver).ThenInclude(dr => dr!.User)
            .Include(d => d.RaisedByUser)
            .FirstOrDefaultAsync(d => d.Id == id);

    public async Task<(bool Success, string Message)> UpdateDisputeAsync(
        int disputeId, DisputeStatus status, string? adminNote, string? resolution, int adminUserId)
    {
        var d = await uow.Disputes.GetByIdAsync(disputeId);
        if (d == null) return (false, "Dispute not found.");
        d.Status = status;
        d.AdminNote = adminNote;
        d.UpdatedAt = DateTime.UtcNow;
        if (status is DisputeStatus.Resolved or DisputeStatus.Closed)
        {
            d.Resolution = resolution;
            d.ResolvedByAdminId = adminUserId;
            d.ResolvedAt = DateTime.UtcNow;
        }
        uow.Disputes.Update(d);
        await uow.SaveChangesAsync();
        return (true, "Dispute updated.");
    }

    // ── Feature 10: Blacklist ────────────────────────────────────────────

    public async Task<(bool Success, string Message)> BlacklistUserAsync(int userId, string reason)
    {
        var u = await uow.Users.GetByIdAsync(userId);
        if (u == null) return (false, "User not found.");
        u.IsBlacklisted = true;
        u.BlacklistReason = reason;
        u.BlacklistedAt = DateTime.UtcNow;
        u.IsActive = false;
        u.UpdatedAt = DateTime.UtcNow;
        uow.Users.Update(u);
        await uow.SaveChangesAsync();
        return (true, "User blacklisted.");
    }

    public async Task<(bool Success, string Message)> UnblacklistUserAsync(int userId)
    {
        var u = await uow.Users.GetByIdAsync(userId);
        if (u == null) return (false, "User not found.");
        u.IsBlacklisted = false;
        u.BlacklistReason = null;
        u.BlacklistedAt = null;
        u.IsActive = true;
        u.UpdatedAt = DateTime.UtcNow;
        uow.Users.Update(u);
        await uow.SaveChangesAsync();
        return (true, "User removed from blacklist.");
    }

    // ── Feature 11: Driver payouts ───────────────────────────────────────

    public async Task<IEnumerable<DriverPayout>> GetPayoutsAsync(int? driverId)
    {
        var q = uow.DriverPayouts.Query()
            .AsNoTracking()
            .Include(p => p.Driver).ThenInclude(d => d.User);

        if (driverId.HasValue)
            return await q.Where(p => p.DriverId == driverId.Value)
                .OrderByDescending(p => p.CreatedAt).ToListAsync();

        return await q.OrderByDescending(p => p.CreatedAt).ToListAsync();
    }

    public async Task<(bool Success, string Message)> CreatePayoutAsync(DriverPayout payout)
    {
        await uow.DriverPayouts.AddAsync(payout);
        await uow.SaveChangesAsync();
        return (true, "Payout created.");
    }

    public async Task<(bool Success, string Message)> UpdatePayoutStatusAsync(
        int payoutId, PayoutStatus status, string? txRef, string? notes, int adminId)
    {
        var p = await uow.DriverPayouts.GetByIdAsync(payoutId);
        if (p == null) return (false, "Payout not found.");
        p.Status = status;
        p.TransactionReference = txRef ?? p.TransactionReference;
        p.Notes = notes ?? p.Notes;
        if (status == PayoutStatus.Paid)
        {
            p.ProcessedByAdminId = adminId;
            p.ProcessedAt = DateTime.UtcNow;
        }
        uow.DriverPayouts.Update(p);
        await uow.SaveChangesAsync();
        return (true, "Payout status updated.");
    }

    // ── Feature 12: System settings ─────────────────────────────────────

    public async Task<IEnumerable<SystemSetting>> GetAllSettingsAsync() =>
        await uow.SystemSettings.Query().AsNoTracking()
            .OrderBy(s => s.GroupName).ThenBy(s => s.Key).ToListAsync();

    public async Task<(bool Success, string Message)> UpsertSettingAsync(
        string key, string value, string? description, string? group)
    {
        var existing = await uow.SystemSettings.Query().FirstOrDefaultAsync(s => s.Key == key);
        if (existing == null)
        {
            await uow.SystemSettings.AddAsync(new SystemSetting
            {
                Key = key, Value = value, Description = description, GroupName = group,
                UpdatedAt = DateTime.UtcNow
            });
        }
        else
        {
            existing.Value = value;
            existing.Description = description ?? existing.Description;
            existing.GroupName = group ?? existing.GroupName;
            existing.UpdatedAt = DateTime.UtcNow;
            uow.SystemSettings.Update(existing);
        }
        await uow.SaveChangesAsync();
        return (true, "Setting saved.");
    }

    // ── Feature 13: Cancellation policies ───────────────────────────────

    public async Task<IEnumerable<CancellationPolicy>> GetCancellationPoliciesAsync() =>
        await uow.CancellationPolicies.Query().AsNoTracking()
            .OrderBy(p => p.CancellationWindowHours).ToListAsync();

    public async Task<(bool Success, string Message)> UpsertCancellationPolicyAsync(CancellationPolicy policy)
    {
        if (policy.IsDefault)
        {
            var others = await uow.CancellationPolicies.Query().Where(p => p.Id != policy.Id).ToListAsync();
            foreach (var o in others) { o.IsDefault = false; uow.CancellationPolicies.Update(o); }
        }

        if (policy.Id == 0)
            await uow.CancellationPolicies.AddAsync(policy);
        else
        {
            var existing = await uow.CancellationPolicies.GetByIdAsync(policy.Id);
            if (existing == null) return (false, "Policy not found.");
            existing.Name = policy.Name;
            existing.CancellationWindowHours = policy.CancellationWindowHours;
            existing.RefundPercent = policy.RefundPercent;
            existing.Description = policy.Description;
            existing.IsDefault = policy.IsDefault;
            existing.IsActive = policy.IsActive;
            existing.UpdatedAt = DateTime.UtcNow;
            uow.CancellationPolicies.Update(existing);
        }
        await uow.SaveChangesAsync();
        return (true, "Cancellation policy saved.");
    }

    public async Task<(bool Success, string Message)> DeleteCancellationPolicyAsync(int id)
    {
        var e = await uow.CancellationPolicies.GetByIdAsync(id);
        if (e == null) return (false, "Not found.");
        uow.CancellationPolicies.Remove(e);
        await uow.SaveChangesAsync();
        return (true, "Policy deleted.");
    }

    // ── Feature 14: Notification templates ──────────────────────────────

    public async Task<IEnumerable<NotificationTemplate>> GetNotificationTemplatesAsync() =>
        await uow.NotificationTemplates.Query().AsNoTracking()
            .OrderBy(t => t.TemplateType).ToListAsync();

    public async Task<(bool Success, string Message)> UpsertNotificationTemplateAsync(NotificationTemplate template)
    {
        var existing = await uow.NotificationTemplates.Query()
            .FirstOrDefaultAsync(t => t.TemplateType == template.TemplateType);

        if (existing == null)
        {
            template.CreatedAt = DateTime.UtcNow;
            await uow.NotificationTemplates.AddAsync(template);
        }
        else
        {
            existing.Subject = template.Subject;
            existing.Body = template.Body;
            existing.IsActive = template.IsActive;
            existing.UpdatedAt = DateTime.UtcNow;
            uow.NotificationTemplates.Update(existing);
        }
        await uow.SaveChangesAsync();
        return (true, "Template saved.");
    }

    // ── Feature 15: Service zones ────────────────────────────────────────

    public async Task<IEnumerable<ServiceZone>> GetServiceZonesAsync() =>
        await uow.ServiceZones.Query().AsNoTracking()
            .OrderBy(z => z.Name).ToListAsync();

    public async Task<(bool Success, string Message)> UpsertServiceZoneAsync(ServiceZone zone)
    {
        if (zone.Id == 0)
            await uow.ServiceZones.AddAsync(zone);
        else
        {
            var existing = await uow.ServiceZones.GetByIdAsync(zone.Id);
            if (existing == null) return (false, "Zone not found.");
            existing.Name = zone.Name;
            existing.Description = zone.Description;
            existing.CenterLatitude = zone.CenterLatitude;
            existing.CenterLongitude = zone.CenterLongitude;
            existing.RadiusKm = zone.RadiusKm;
            existing.BoundaryJson = zone.BoundaryJson;
            existing.IsActive = zone.IsActive;
            existing.UpdatedAt = DateTime.UtcNow;
            uow.ServiceZones.Update(existing);
        }
        await uow.SaveChangesAsync();
        return (true, "Zone saved.");
    }

    public async Task<(bool Success, string Message)> DeleteServiceZoneAsync(int id)
    {
        var e = await uow.ServiceZones.GetByIdAsync(id);
        if (e == null) return (false, "Not found.");
        uow.ServiceZones.Remove(e);
        await uow.SaveChangesAsync();
        return (true, "Zone deleted.");
    }
}
