using BookMyCab.Application.Interfaces;
using BookMyCab.Domain.Entities;
using BookMyCab.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace BookMyCab.Application.Services;

public class DriverService(IUnitOfWork uow, INotificationService notificationService) : IDriverService
{
    public async Task<(bool Success, string Message)> RegisterDriverAsync(
        int userId, string licenseNumber, string vehicleMake, string vehicleModel,
        string vehicleColor, string registrationNumber, int year, int cabTypeId)
    {
        var existing = await uow.Drivers.Query().AnyAsync(d => d.UserId == userId);
        if (existing) return (false, "Driver profile already exists.");

        var driver = new Driver
        {
            UserId = userId,
            LicenseNumber = licenseNumber,
            Status = DriverStatus.Pending
        };
        await uow.Drivers.AddAsync(driver);
        await uow.SaveChangesAsync();

        var vehicle = new Vehicle
        {
            DriverId = driver.Id,
            CabTypeId = cabTypeId,
            Make = vehicleMake,
            Model = vehicleModel,
            Color = vehicleColor,
            RegistrationNumber = registrationNumber,
            Year = year
        };
        await uow.Vehicles.AddAsync(vehicle);
        await uow.SaveChangesAsync();
        return (true, "Driver registration submitted for approval.");
    }

    public async Task<Driver?> GetDriverByUserIdAsync(int userId) =>
        await uow.Drivers.Query()
            .AsNoTracking()
            .Include(d => d.User)
            .Include(d => d.Vehicle).ThenInclude(v => v!.CabType)
            .FirstOrDefaultAsync(d => d.UserId == userId);

    public async Task<Driver?> GetDriverByIdAsync(int id) =>
        await uow.Drivers.Query()
            .AsNoTracking()
            .Include(d => d.User)
            .Include(d => d.Vehicle).ThenInclude(v => v!.CabType)
            .Include(d => d.Documents)
            .Include(d => d.Bookings).ThenInclude(b => b.Customer)
            .Include(d => d.Bookings).ThenInclude(b => b.CabType)
            .FirstOrDefaultAsync(d => d.Id == id);

    public async Task<IEnumerable<Driver>> GetAllDriversAsync() =>
        await uow.Drivers.Query()
            .AsNoTracking()
            .Include(d => d.User)
            .Include(d => d.Vehicle).ThenInclude(v => v!.CabType)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync();

    public async Task<IEnumerable<Driver>> GetApprovedOnlineDriversAsync() =>
        await uow.Drivers.Query()
            .AsNoTracking()
            .Include(d => d.User)
            .Include(d => d.Vehicle)
            .Where(d => d.Status == DriverStatus.Approved && d.OnlineStatus == OnlineStatus.Online)
            .ToListAsync();

    public async Task<IEnumerable<Booking>> GetDriverBookingsAsync(int driverId) =>
        await uow.Bookings.Query()
            .AsNoTracking()
            .Where(b => b.DriverId == driverId)
            .Include(b => b.Customer)
            .Include(b => b.CabType)
            .Include(b => b.Payment)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();

    public async Task<(bool Success, string Message)> ApproveDriverAsync(int driverId, string? remarks = null)
    {
        var driver = await uow.Drivers.Query()
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.Id == driverId);
        if (driver == null) return (false, "Driver not found.");
        driver.Status = DriverStatus.Approved;
        driver.AdminRemarks = remarks;
        driver.ApprovedAt = DateTime.UtcNow;
        uow.Drivers.Update(driver);
        await uow.SaveChangesAsync();
        await notificationService.CreateAsync(
            driver.UserId,
            NotificationType.General,
            "Application Approved 🎉",
            "Congratulations! Your driver application has been approved. You can now go online and start accepting bookings.");
        return (true, "Driver approved.");
    }

    public async Task<(bool Success, string Message)> RejectDriverAsync(int driverId, string remarks)
    {
        var driver = await uow.Drivers.Query()
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.Id == driverId);
        if (driver == null) return (false, "Driver not found.");
        driver.Status = DriverStatus.Rejected;
        driver.AdminRemarks = remarks;
        uow.Drivers.Update(driver);
        await uow.SaveChangesAsync();
        await notificationService.CreateAsync(
            driver.UserId,
            NotificationType.General,
            "Application Update",
            $"Your driver application has been reviewed. Reason: {remarks}. Please contact support for more information.");
        return (true, "Driver rejected.");
    }

    public async Task<(bool Success, string Message)> BlockDriverAsync(int driverId, string? reason = null)
    {
        var driver = await uow.Drivers.Query()
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.Id == driverId);
        if (driver == null) return (false, "Driver not found.");
        driver.Status = DriverStatus.Blocked;
        driver.OnlineStatus = OnlineStatus.Offline;
        if (!string.IsNullOrWhiteSpace(reason)) driver.AdminRemarks = reason;
        uow.Drivers.Update(driver);
        await uow.SaveChangesAsync();
        var reasonPart = string.IsNullOrWhiteSpace(reason) ? string.Empty : $" Reason: {reason}.";
        await notificationService.CreateAsync(
            driver.UserId,
            NotificationType.General,
            "Account Suspended",
            $"Your driver account has been suspended.{reasonPart} Please contact support for assistance.");
        return (true, "Driver blocked.");
    }

    public async Task<(bool Success, string Message)> UnblockDriverAsync(int driverId)
    {
        var driver = await uow.Drivers.Query()
            .Include(d => d.User)
            .Include(d => d.Documents)
            .FirstOrDefaultAsync(d => d.Id == driverId);
        if (driver == null) return (false, "Driver not found.");

        var requiredTypes = Enum.GetValues<DocumentType>().ToHashSet();
        var verifiedTypes = driver.Documents
            .Where(d => d.IsVerified && !d.IsRejected)
            .Select(d => d.DocumentType)
            .ToHashSet();
        var missing = requiredTypes.Except(verifiedTypes).ToList();
        if (missing.Count > 0)
            return (false, $"Cannot unblock: {missing.Count} document(s) not verified — {string.Join(", ", missing)}.");

        driver.Status = DriverStatus.Approved;
        driver.AdminRemarks = null;
        uow.Drivers.Update(driver);
        await uow.SaveChangesAsync();
        await notificationService.CreateAsync(
            driver.UserId,
            NotificationType.General,
            "Account Reinstated 🎉",
            "Your driver account has been reinstated. You can now go online and start accepting bookings.");
        return (true, "Driver unblocked successfully.");
    }

    public async Task<(bool Success, string Message)> RejectDocumentAsync(int documentId, string? reason = null)
    {
        var doc = await uow.Documents.Query()
            .Include(d => d.Driver).ThenInclude(d => d.User)
            .FirstOrDefaultAsync(d => d.Id == documentId);
        if (doc == null) return (false, "Document not found.");

        doc.IsRejected = true;
        doc.IsVerified = false;
        doc.VerifiedAt = null;
        doc.RejectedAt = DateTime.UtcNow;
        doc.RejectionReason = reason;
        uow.Documents.Update(doc);

        var driver = doc.Driver;
        driver.Status = DriverStatus.Blocked;
        driver.OnlineStatus = OnlineStatus.Offline;
        driver.AdminRemarks = $"Document rejected: {doc.DocumentType}.{(reason != null ? $" {reason}" : "")}";
        uow.Drivers.Update(driver);
        await uow.SaveChangesAsync();

        var reasonPart = string.IsNullOrWhiteSpace(reason) ? string.Empty : $" Reason: {reason}.";
        await notificationService.CreateAsync(
            driver.UserId,
            NotificationType.General,
            "Document Rejected",
            $"Your {doc.DocumentType} document was rejected.{reasonPart} Your account has been suspended. Please re-upload a valid document and contact support.");
        return (true, "Document rejected and driver blocked.");
    }

    public async Task<OnlineStatus> ToggleOnlineStatusAsync(int driverId)
    {
        var driver = await uow.Drivers.GetByIdAsync(driverId);
        if (driver == null) return OnlineStatus.Offline;
        driver.OnlineStatus = driver.OnlineStatus == OnlineStatus.Online
            ? OnlineStatus.Offline : OnlineStatus.Online;
        uow.Drivers.Update(driver);
        await uow.SaveChangesAsync();
        return driver.OnlineStatus;
    }

    public async Task<IEnumerable<Booking>> GetPendingRequestsAsync(int driverId)
    {
        var driver = await uow.Drivers.Query()
            .AsNoTracking()
            .Include(d => d.Vehicle)
            .FirstOrDefaultAsync(d => d.Id == driverId);

        var query = uow.Bookings.Query()
            .AsNoTracking()
            .Include(b => b.Customer)
            .Include(b => b.CabType)
            .Where(b => b.Status == BookingStatus.Pending && b.DriverId == null);

        // Filter by driver's cab type when possible
        if (driver?.Vehicle?.CabTypeId != null)
            query = query.Where(b => b.CabTypeId == driver.Vehicle.CabTypeId);

        return await query.OrderBy(b => b.ScheduledAt).ToListAsync();
    }

    public async Task<(bool Success, string Message)> AcceptBookingAsync(int bookingId, int driverId)
    {
        var driver = await uow.Drivers.GetByIdAsync(driverId);
        if (driver == null || driver.Status != DriverStatus.Approved)
            return (false, "Driver not authorized.");

        var booking = await uow.Bookings.GetByIdAsync(bookingId);
        if (booking == null || booking.Status != BookingStatus.Pending)
            return (false, "Booking is no longer available.");

        booking.DriverId = driverId;
        booking.Status = BookingStatus.Confirmed;
        booking.UpdatedAt = DateTime.UtcNow;
        uow.Bookings.Update(booking);
        await uow.BookingStatusHistories.AddAsync(new BookingStatusHistory
        {
            BookingId = bookingId,
            Status = BookingStatus.Confirmed,
            Remarks = "Driver accepted",
            ChangedByUserId = driver.UserId
        });
        await uow.SaveChangesAsync();
        return (true, "Booking accepted.");
    }

    public async Task<(bool Success, string Message)> RejectBookingAsync(int bookingId, int driverId)
    {
        var booking = await uow.Bookings.GetByIdAsync(bookingId);
        if (booking == null || booking.DriverId != driverId)
            return (false, "Booking not found.");

        booking.DriverId = null;
        booking.Status = BookingStatus.Pending;
        booking.UpdatedAt = DateTime.UtcNow;
        uow.Bookings.Update(booking);
        await uow.SaveChangesAsync();
        return (true, "Booking rejected.");
    }

    public async Task<(bool Success, string Message)> StartTripAsync(int bookingId, int driverId)
    {
        var booking = await uow.Bookings.GetByIdAsync(bookingId);
        if (booking == null || booking.DriverId != driverId)
            return (false, "Booking not found.");
        if (booking.Status != BookingStatus.Confirmed && booking.Status != BookingStatus.DriverAssigned)
            return (false, "Trip cannot be started.");

        booking.Status = BookingStatus.OnTrip;
        booking.StartedAt = DateTime.UtcNow;
        booking.UpdatedAt = DateTime.UtcNow;
        uow.Bookings.Update(booking);
        await uow.BookingStatusHistories.AddAsync(new BookingStatusHistory
        {
            BookingId = bookingId,
            Status = BookingStatus.OnTrip,
            Remarks = "Trip started"
        });
        await uow.SaveChangesAsync();
        return (true, "Trip started.");
    }

    public async Task<(bool Success, string Message)> EndTripAsync(int bookingId, int driverId, double actualKm)
    {
        var booking = await uow.Bookings.Query()
            .Include(b => b.CabType)
            .Include(b => b.Payment)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.DriverId == driverId);

        if (booking == null || booking.Status != BookingStatus.OnTrip)
            return (false, "Invalid trip.");

        booking.ActualDistanceKm = actualKm;
        var fare = booking.CabType.BaseFare + (decimal)actualKm * booking.CabType.PerKmRate;
        if (booking.IsAcRequired) fare = Math.Round(fare * 1.10m, 2);
        var actualFare = Math.Max(fare, booking.CabType.MinimumFare);
        booking.ActualFare = actualFare;
        var subtotal = actualFare - (booking.DiscountAmount ?? 0);
        var tax = Math.Round(subtotal * 0.05m, 2);
        booking.TaxAmount = tax;
        booking.FinalFare = subtotal + tax;
        booking.Status = BookingStatus.Completed;
        booking.CompletedAt = DateTime.UtcNow;
        booking.UpdatedAt = DateTime.UtcNow;
        uow.Bookings.Update(booking);

        var driver = await uow.Drivers.GetByIdAsync(driverId);
        if (driver != null)
        {
            driver.TotalEarnings += booking.FinalFare!.Value * 0.8m;
            uow.Drivers.Update(driver);
        }

        await uow.BookingStatusHistories.AddAsync(new BookingStatusHistory
        {
            BookingId = bookingId,
            Status = BookingStatus.Completed,
            Remarks = $"Trip completed. Distance: {actualKm} km"
        });
        await uow.SaveChangesAsync();
        await RecalculateRatingAsync(driverId);
        return (true, "Trip completed.");
    }

    public async Task<(bool Success, string Message)> UploadDocumentAsync(int driverId, DocumentType type, string filePath, DateTime? expiryDate = null)
    {
        var existing = await uow.Documents.Query()
            .FirstOrDefaultAsync(d => d.DriverId == driverId && d.DocumentType == type);

        if (existing != null)
        {
            existing.FilePath = filePath;
            existing.IsVerified = false;
            existing.VerifiedAt = null;
            existing.UploadedAt = DateTime.UtcNow;
            existing.ExpiryDate = expiryDate;
            uow.Documents.Update(existing);
        }
        else
        {
            await uow.Documents.AddAsync(new Document
            {
                DriverId = driverId,
                DocumentType = type,
                FilePath = filePath,
                ExpiryDate = expiryDate
            });
        }
        await uow.SaveChangesAsync();
        return (true, "Document uploaded successfully.");
    }

    public async Task<(bool Success, string Message)> VerifyDocumentAsync(int documentId)
    {
        var doc = await uow.Documents.GetByIdAsync(documentId);
        if (doc == null) return (false, "Document not found.");
        doc.IsVerified = true;
        doc.VerifiedAt = DateTime.UtcNow;
        uow.Documents.Update(doc);
        await uow.SaveChangesAsync();
        return (true, "Document verified.");
    }

    public async Task<(bool Success, string Message)> UpdateDriverAsync(int driverId, string fullName, string email,
        string phone, string licenseNumber, DateTime? licenseExpiry, string vehicleMake, string vehicleModel, string vehicleColor,
        string registrationNumber, int year, int cabTypeId,
        DateTime? insuranceExpiry = null, DateTime? pollutionExpiry = null,
        DateTime? fitnessExpiry = null, DateTime? rcExpiry = null, DateTime? permitExpiry = null)
    {
        var driver = await uow.Drivers.Query()
            .Include(d => d.User)
            .Include(d => d.Vehicle)
            .Include(d => d.Documents)
            .FirstOrDefaultAsync(d => d.Id == driverId);
        if (driver == null) return (false, "Driver not found.");

        driver.User.FullName = fullName;
        driver.User.Email = email;
        driver.User.Phone = phone;
        driver.User.UpdatedAt = DateTime.UtcNow;
        uow.Users.Update(driver.User);

        driver.LicenseNumber = licenseNumber;
        driver.LicenseExpiry = licenseExpiry;
        uow.Drivers.Update(driver);

        if (driver.Vehicle != null)
        {
            driver.Vehicle.Make = vehicleMake;
            driver.Vehicle.Model = vehicleModel;
            driver.Vehicle.Color = vehicleColor;
            driver.Vehicle.RegistrationNumber = registrationNumber;
            driver.Vehicle.Year = year;
            driver.Vehicle.CabTypeId = cabTypeId;
            uow.Vehicles.Update(driver.Vehicle);
        }

        // Upsert Document records — single source of truth for cert expiry dates
        var certExpiries = new (Domain.Enums.DocumentType Type, DateTime? Expiry)[]
        {
            (Domain.Enums.DocumentType.DrivingLicense,   licenseExpiry),
            (Domain.Enums.DocumentType.VehicleRC,        rcExpiry),
            (Domain.Enums.DocumentType.VehiclePUC,       pollutionExpiry),
            (Domain.Enums.DocumentType.VehicleInsurance, insuranceExpiry),
            (Domain.Enums.DocumentType.VehicleFitness,   fitnessExpiry),
            (Domain.Enums.DocumentType.VehiclePermit,    permitExpiry),
        };
        foreach (var (docType, expiry) in certExpiries)
        {
            var existing = driver.Documents.FirstOrDefault(d => d.DocumentType == docType);
            if (existing != null)
            {
                existing.ExpiryDate = expiry;
                uow.Documents.Update(existing);
            }
            else if (expiry.HasValue)
            {
                await uow.Documents.AddAsync(new Domain.Entities.Document
                {
                    DriverId = driverId,
                    DocumentType = docType,
                    FilePath = string.Empty,
                    ExpiryDate = expiry
                });
            }
        }

        await uow.SaveChangesAsync();
        return (true, "Driver details updated successfully.");
    }

    public async Task<(bool Success, string Message)> UpdateProfilePhotoAsync(int driverId, string photoPath)
    {
        var driver = await uow.Drivers.GetByIdAsync(driverId);
        if (driver == null) return (false, "Driver not found.");
        driver.ProfilePhotoPath = photoPath;
        uow.Drivers.Update(driver);
        await uow.SaveChangesAsync();
        return (true, "Profile photo updated.");
    }

    public async Task<(bool Success, string Message)> UpdateVehicleAsync(
        int driverId, string make, string model, string color,
        string registrationNumber, int year, int cabTypeId,
        DateTime? insuranceExpiry, DateTime? pollutionExpiry,
        DateTime? fitnessExpiry, DateTime? rcExpiry, DateTime? permitExpiry)
    {
        var vehicle = await uow.Vehicles.Query()
            .FirstOrDefaultAsync(v => v.DriverId == driverId);
        if (vehicle == null) return (false, "Vehicle not found.");

        vehicle.Make = make;
        vehicle.Model = model;
        vehicle.Color = color;
        vehicle.RegistrationNumber = registrationNumber;
        vehicle.Year = year;
        vehicle.CabTypeId = cabTypeId;
        vehicle.InsuranceExpiry = insuranceExpiry;
        vehicle.PollutionExpiry = pollutionExpiry;
        vehicle.FitnessExpiry = fitnessExpiry;
        vehicle.RCExpiry = rcExpiry;
        vehicle.PermitExpiry = permitExpiry;
        uow.Vehicles.Update(vehicle);
        await uow.SaveChangesAsync();
        return (true, "Vehicle details updated.");
    }

    public async Task<(bool Success, string Message)> UpdateDocumentExpiryAsync(int driverId, DocumentType type, DateTime expiryDate)
    {
        var doc = await uow.Documents.Query()
            .FirstOrDefaultAsync(d => d.DriverId == driverId && d.DocumentType == type);
        if (doc == null) return (false, "Document not found. Please upload the document first.");
        doc.ExpiryDate = expiryDate;
        uow.Documents.Update(doc);
        await uow.SaveChangesAsync();
        return (true, "Expiry date updated.");
    }

    public async Task<Booking?> GetActiveBookingAsync(int driverId) =>
        await uow.Bookings.Query()
            .AsNoTracking()
            .Include(b => b.Customer)
            .Include(b => b.CabType)
            .Where(b => b.DriverId == driverId &&
                        (b.Status == BookingStatus.Confirmed ||
                         b.Status == BookingStatus.DriverAssigned ||
                         b.Status == BookingStatus.OnTrip))
            .OrderByDescending(b => b.UpdatedAt)
            .FirstOrDefaultAsync();

    public async Task<Booking?> GetTripDetailAsync(int bookingId, int driverId) =>
        await uow.Bookings.Query()
            .AsNoTracking()
            .Include(b => b.Customer)
            .Include(b => b.CabType)
            .Include(b => b.Review)
            .Include(b => b.Payment)
            .Include(b => b.StatusHistory)
            .Include(b => b.ExtraCharges)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.DriverId == driverId);

    public async Task<IEnumerable<DriverPayout>> GetDriverPayoutsAsync(int driverId) =>
        await uow.DriverPayouts.Query()
            .AsNoTracking()
            .Where(p => p.DriverId == driverId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

    public async Task<(bool Success, string Message)> RequestPayoutAsync(
        int driverId, decimal amount, DateTime periodFrom, DateTime periodTo)
    {
        var driver = await uow.Drivers.GetByIdAsync(driverId);
        if (driver == null) return (false, "Driver not found.");
        if (amount <= 0) return (false, "Amount must be greater than zero.");

        var pendingExists = await uow.DriverPayouts.Query()
            .AnyAsync(p => p.DriverId == driverId && p.Status == PayoutStatus.Pending);
        if (pendingExists) return (false, "You already have a pending payout request.");

        await uow.DriverPayouts.AddAsync(new DriverPayout
        {
            DriverId = driverId,
            Amount = amount,
            PeriodFrom = periodFrom,
            PeriodTo = periodTo,
            Status = PayoutStatus.Pending
        });
        await uow.SaveChangesAsync();
        return (true, "Payout request submitted successfully.");
    }

    public async Task<(bool Success, string Message)> CancelAssignedTripAsync(int bookingId, int driverId, string reason)
    {
        var booking = await uow.Bookings.GetByIdAsync(bookingId);
        if (booking == null || booking.DriverId != driverId)
            return (false, "Booking not found.");
        if (booking.Status == BookingStatus.OnTrip)
            return (false, "Cannot cancel a trip that has already started.");
        if (booking.Status != BookingStatus.Confirmed && booking.Status != BookingStatus.DriverAssigned)
            return (false, "Booking cannot be cancelled at this stage.");

        booking.DriverId = null;
        booking.Status = BookingStatus.Pending;
        booking.UpdatedAt = DateTime.UtcNow;
        uow.Bookings.Update(booking);
        await uow.BookingStatusHistories.AddAsync(new BookingStatusHistory
        {
            BookingId = bookingId,
            Status = BookingStatus.Pending,
            Remarks = $"Driver cancelled: {reason}"
        });
        await uow.SaveChangesAsync();
        return (true, "Trip cancelled. Booking is back in the queue.");
    }

    public async Task RecalculateRatingAsync(int driverId)
    {
        var reviews = await uow.Reviews.Query()
            .AsNoTracking()
            .Where(r => r.DriverId == driverId)
            .Select(r => r.Rating)
            .ToListAsync();

        if (reviews.Count == 0) return;

        var driver = await uow.Drivers.GetByIdAsync(driverId);
        if (driver == null) return;

        driver.Rating = Math.Round(reviews.Average(), 2);
        driver.TotalRatings = reviews.Count;
        uow.Drivers.Update(driver);
        await uow.SaveChangesAsync();
    }

    public async Task<object> GetEarningsSummaryAsync(int driverId)
    {
        var today = DateTime.UtcNow.Date;
        var weekStart = today.AddDays(-(int)today.DayOfWeek);
        var monthStart = new DateTime(today.Year, today.Month, 1);

        var completedBookings = await uow.Bookings.Query()
            .AsNoTracking()
            .Where(b => b.DriverId == driverId && b.Status == BookingStatus.Completed)
            .Select(b => new { b.CompletedAt, b.FinalFare })
            .ToListAsync();

        return new
        {
            TodayEarnings = completedBookings
                .Where(b => b.CompletedAt?.Date == today)
                .Sum(b => (b.FinalFare ?? 0) * 0.8m),
            WeekEarnings = completedBookings
                .Where(b => b.CompletedAt?.Date >= weekStart)
                .Sum(b => (b.FinalFare ?? 0) * 0.8m),
            MonthEarnings = completedBookings
                .Where(b => b.CompletedAt?.Date >= monthStart)
                .Sum(b => (b.FinalFare ?? 0) * 0.8m),
            TotalTrips = completedBookings.Count,
            TodayTrips = completedBookings.Count(b => b.CompletedAt?.Date == today)
        };
    }
}
