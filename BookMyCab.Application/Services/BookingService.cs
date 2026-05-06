using System.Text.Json;
using BookMyCab.Application.Interfaces;
using BookMyCab.Domain.Entities;
using BookMyCab.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace BookMyCab.Application.Services;

public class BookingService(IUnitOfWork uow, INotificationService notifications) : IBookingService
{
    public async Task<(bool Success, string Message, Booking? Booking)> CreateBookingAsync(Booking booking)
    {
        booking.BookingNumber = GenerateBookingNumber();
        booking.Status = BookingStatus.Pending;
        booking.CreatedAt = DateTime.UtcNow;

        await uow.Bookings.AddAsync(booking);
        await uow.BookingStatusHistories.AddAsync(new BookingStatusHistory
        {
            Booking = booking,
            Status = BookingStatus.Pending,
            Remarks = "Booking created"
        });
        await uow.SaveChangesAsync();

        if (booking.CouponId.HasValue)
        {
            var coupon = await uow.Coupons.GetByIdAsync(booking.CouponId.Value);
            if (coupon != null)
            {
                coupon.UsageCount++;
                uow.Coupons.Update(coupon);
                await uow.SaveChangesAsync();
            }
        }

        await notifications.CreateAsync(booking.CustomerId, NotificationType.BookingConfirmed,
            "Booking Confirmed", $"Your booking #{booking.BookingNumber} has been placed.", booking.Id);

        return (true, "Booking created successfully.", booking);
    }

    public async Task<Booking?> GetBookingByIdAsync(int id) =>
        await uow.Bookings.Query()
            .AsNoTracking()
            .Include(b => b.Customer)
            .Include(b => b.Driver).ThenInclude(d => d!.User)
            .Include(b => b.Driver).ThenInclude(d => d!.Vehicle)
            .Include(b => b.CabType)
            .Include(b => b.RentalPackage)
            .Include(b => b.Payment).ThenInclude(p => p!.PartialPaymentRecords)
            .Include(b => b.Review)
            .Include(b => b.StatusHistory)
            .Include(b => b.Coupon)
            .Include(b => b.ExtraCharges)
            .FirstOrDefaultAsync(b => b.Id == id);

    public async Task<Booking?> GetBookingByNumberAsync(string bookingNumber) =>
        await uow.Bookings.Query()
            .AsNoTracking()
            .Include(b => b.Customer)
            .Include(b => b.Driver).ThenInclude(d => d!.User)
            .Include(b => b.CabType)
            .Include(b => b.Payment)
            .FirstOrDefaultAsync(b => b.BookingNumber == bookingNumber);

    public async Task<IEnumerable<Booking>> GetCustomerBookingsAsync(int customerId) =>
        await uow.Bookings.Query()
            .AsNoTracking()
            .Where(b => b.CustomerId == customerId)
            .Include(b => b.CabType)
            .Include(b => b.Driver).ThenInclude(d => d!.User)
            .Include(b => b.Payment)
            .Include(b => b.Review)
            .OrderByDescending(b => b.CreatedAt)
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

    public async Task<IEnumerable<Booking>> GetAllBookingsAsync() =>
        await uow.Bookings.Query()
            .AsNoTracking()
            .Include(b => b.Customer)
            .Include(b => b.Driver).ThenInclude(d => d!.User)
            .Include(b => b.CabType)
            .Include(b => b.Payment)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();

    public async Task<(bool Success, string Message)> CancelBookingAsync(int bookingId, int userId, string reason)
    {
        var booking = await uow.Bookings.GetByIdAsync(bookingId);
        if (booking == null) return (false, "Booking not found.");
        if (booking.CustomerId != userId) return (false, "Unauthorized.");
        if (booking.Status is BookingStatus.Completed or BookingStatus.Cancelled)
            return (false, "Cannot cancel a completed or already cancelled booking.");

        booking.Status = BookingStatus.Cancelled;
        booking.CancellationReason = reason;
        booking.CancelledAt = DateTime.UtcNow;
        booking.UpdatedAt = DateTime.UtcNow;
        uow.Bookings.Update(booking);

        await uow.BookingStatusHistories.AddAsync(new BookingStatusHistory
        {
            BookingId = bookingId,
            Status = BookingStatus.Cancelled,
            Remarks = reason,
            ChangedByUserId = userId
        });
        await uow.SaveChangesAsync();
        return (true, "Booking cancelled.");
    }

    public async Task<(bool Success, string Message)> UpdateBookingStatusAsync(
        int bookingId, BookingStatus status, int? changedByUserId = null, string? remarks = null)
    {
        var booking = await uow.Bookings.GetByIdAsync(bookingId);
        if (booking == null) return (false, "Booking not found.");

        var validTransitions = new Dictionary<BookingStatus, BookingStatus[]>
        {
            [BookingStatus.Pending]        = [BookingStatus.Confirmed,      BookingStatus.Cancelled],
            [BookingStatus.Confirmed]      = [BookingStatus.DriverAssigned, BookingStatus.Cancelled],
            [BookingStatus.DriverAssigned] = [BookingStatus.OnTrip,         BookingStatus.Cancelled],
            [BookingStatus.OnTrip]         = [BookingStatus.Completed,      BookingStatus.Cancelled],
        };

        if (!validTransitions.TryGetValue(booking.Status, out var allowed) || !allowed.Contains(status))
            return (false, $"Cannot change status from '{booking.Status}' to '{status}'. Please follow the correct flow.");

        booking.Status = status;
        booking.UpdatedAt = DateTime.UtcNow;

        if (status == BookingStatus.OnTrip) booking.StartedAt = DateTime.UtcNow;
        if (status == BookingStatus.Completed) booking.CompletedAt = DateTime.UtcNow;
        if (status == BookingStatus.Cancelled)
        {
            booking.CancelledAt = DateTime.UtcNow;
            if (!string.IsNullOrWhiteSpace(remarks))
                booking.CancellationReason = remarks;
        }

        uow.Bookings.Update(booking);
        await uow.BookingStatusHistories.AddAsync(new BookingStatusHistory
        {
            BookingId = bookingId,
            Status = status,
            Remarks = remarks,
            ChangedByUserId = changedByUserId
        });
        await uow.SaveChangesAsync();

        var (notifType, notifTitle, notifMsg) = status switch
        {
            BookingStatus.Confirmed => (NotificationType.BookingConfirmed, "Booking Confirmed",
                string.IsNullOrWhiteSpace(remarks) ? "Your booking has been confirmed." : $"Your booking has been confirmed. Note: {remarks}"),
            BookingStatus.DriverAssigned => (NotificationType.DriverAssigned, "Driver Assigned",
                "A driver has been assigned to your booking. Check your booking for driver details."),
            BookingStatus.OnTrip => (NotificationType.TripStarted, "Trip Started",
                "Your trip has started. Have a safe journey!"),
            BookingStatus.Completed => (NotificationType.TripCompleted, "Trip Completed",
                "Your trip has been completed. Thank you for riding with BookMyCab!"),
            BookingStatus.Cancelled => (NotificationType.BookingCancelled, "Booking Cancelled",
                string.IsNullOrWhiteSpace(remarks) ? "Your booking has been cancelled." : $"Your booking has been cancelled. Reason: {remarks}"),
            _ => (NotificationType.General, "Booking Updated", $"Your booking status has been updated to {status}.")
        };
        await notifications.CreateAsync(booking.CustomerId, notifType, notifTitle, notifMsg, bookingId);

        return (true, "Status updated.");
    }

    public async Task<(bool Success, string Message)> AssignDriverAsync(int bookingId, int driverId)
    {
        var booking = await uow.Bookings.GetByIdAsync(bookingId);
        if (booking == null) return (false, "Booking not found.");

        bool isReassignment = booking.DriverId.HasValue && booking.DriverId != driverId;
        booking.DriverId = driverId;
        booking.UpdatedAt = DateTime.UtcNow;

        if (isReassignment)
        {
            // Driver swap: log DriverChanged without altering the booking status
            await uow.BookingStatusHistories.AddAsync(new BookingStatusHistory
            {
                BookingId = bookingId,
                Status = BookingStatus.DriverChanged,
                Remarks = "Driver changed by admin"
            });
        }
        else
        {
            // First assignment: auto-advance Pending → Confirmed → DriverAssigned
            if (booking.Status == BookingStatus.Pending)
            {
                await uow.BookingStatusHistories.AddAsync(new BookingStatusHistory
                {
                    BookingId = bookingId,
                    Status = BookingStatus.Confirmed,
                    Remarks = "Booking confirmed"
                });
            }

            if (booking.Status is BookingStatus.Pending or BookingStatus.Confirmed)
            {
                booking.Status = BookingStatus.DriverAssigned;
                await uow.BookingStatusHistories.AddAsync(new BookingStatusHistory
                {
                    BookingId = bookingId,
                    Status = BookingStatus.DriverAssigned,
                    Remarks = "Driver assigned"
                });
            }
        }

        uow.Bookings.Update(booking);
        await uow.SaveChangesAsync();

        await notifications.CreateAsync(booking.CustomerId, NotificationType.DriverAssigned,
            "Driver Assigned", "A driver has been assigned to your booking.", bookingId);

        return (true, isReassignment ? "Driver changed successfully." : "Driver assigned successfully.");
    }

    public async Task<decimal> EstimateFareAsync(int cabTypeId, double distanceKm, int? rentalPackageId = null)
    {
        if (rentalPackageId.HasValue)
        {
            var pkg = await uow.RentalPackages.GetByIdAsync(rentalPackageId.Value);
            return pkg?.Price ?? 0;
        }

        var cabType = await uow.CabTypes.GetByIdAsync(cabTypeId);
        if (cabType == null) return 0;

        var fare = cabType.BaseFare + (decimal)distanceKm * cabType.PerKmRate;
        return Math.Max(fare, cabType.MinimumFare);
    }

    public async Task<(bool Success, string Message, decimal Discount)> ApplyCouponAsync(
        string code, decimal orderAmount, int? userId = null)
    {
        var coupon = await uow.Coupons.Query()
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Code == code.ToUpper() && c.IsActive
                && c.ValidFrom <= DateTime.UtcNow && c.ValidTo >= DateTime.UtcNow);

        if (coupon == null) return (false, "Invalid or expired coupon.", 0);
        if (orderAmount < coupon.MinOrderAmount)
            return (false, $"Minimum order amount is ₹{coupon.MinOrderAmount}.", 0);
        if (coupon.UsageLimit.HasValue && coupon.UsageCount >= coupon.UsageLimit)
            return (false, "Coupon usage limit reached.", 0);

        if (coupon.IsOneTimePerUser && userId.HasValue)
        {
            var alreadyUsed = await uow.Bookings.Query()
                .AsNoTracking()
                .AnyAsync(b => b.CouponId == coupon.Id && b.CustomerId == userId.Value
                    && b.Status != BookMyCab.Domain.Enums.BookingStatus.Cancelled);
            if (alreadyUsed)
                return (false, "You have already used this coupon.", 0);
        }

        decimal discount = coupon.IsPercentage
            ? orderAmount * coupon.DiscountValue / 100
            : coupon.DiscountValue;

        if (coupon.MaxDiscountAmount.HasValue)
            discount = Math.Min(discount, coupon.MaxDiscountAmount.Value);

        return (true, $"Coupon applied! You save ₹{discount:F2}.", discount);
    }

    public async Task<(bool Success, string Message)> CreatePaymentAsync(int bookingId, PaymentMethod method)
    {
        var booking = await uow.Bookings.Query()
            .Include(b => b.Payment)
            .FirstOrDefaultAsync(b => b.Id == bookingId);

        if (booking == null) return (false, "Booking not found.");
        if (booking.Payment != null) return (false, "Payment already recorded.");

        var payment = new Payment
        {
            BookingId = bookingId,
            Method = method,
            Amount = booking.FinalFare ?? booking.EstimatedFare,
            Status = method == PaymentMethod.Cash ? PaymentStatus.Pending : PaymentStatus.Paid,
            TransactionReference = method != PaymentMethod.Cash
                ? $"TXN{DateTime.UtcNow.Ticks}" : null,
            PaidAt = method != PaymentMethod.Cash ? DateTime.UtcNow : null
        };

        await uow.Payments.AddAsync(payment);

        await uow.AccountTransactions.AddAsync(new AccountTransaction
        {
            TransactionNumber = $"TXN{DateTime.UtcNow.Ticks}",
            Type = TransactionType.Credit,
            Source = TransactionSource.Booking,
            Amount = payment.Amount,
            Description = $"Booking payment received",
            BookingId = bookingId,
            ReferenceNumber = payment.TransactionReference,
            PaymentMethod = method,
            TransactionDate = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        });

        await uow.SaveChangesAsync();
        return (true, "Payment recorded.");
    }

    public async Task<(bool Success, string Message)> UpdateActualDistanceAsync(
        int bookingId, double actualDistanceKm, string? remarks, int changedByUserId, string? ipAddress = null)
    {
        var booking = await uow.Bookings.Query()
            .Include(b => b.CabType)
            .Include(b => b.Payment)
            .Include(b => b.ExtraCharges)
            .FirstOrDefaultAsync(b => b.Id == bookingId);

        if (booking == null) return (false, "Booking not found.");
        if (booking.BookingType == BookingType.Rental)
            return (false, "Distance adjustment does not apply to rental bookings.");
        if (actualDistanceKm <= 0) return (false, "Distance must be greater than 0.");

        var cab = booking.CabType;
        var newFare = Math.Max(cab.MinimumFare, cab.BaseFare + (decimal)actualDistanceKm * cab.PerKmRate);
        if (booking.IsAcRequired) newFare = Math.Round(newFare * 1.10m, 2);
        var newSubtotal = booking.DiscountAmount.HasValue && booking.DiscountAmount > 0
            ? Math.Max(0, newFare - booking.DiscountAmount.Value)
            : newFare;
        var newTax = Math.Round(newSubtotal * 0.05m, 2);
        var extraChargesSum = booking.ExtraCharges.Sum(e => e.Amount);
        var newFinalFare = newSubtotal + newTax + extraChargesSum;

        var oldValues = JsonSerializer.Serialize(new
        {
            ActualDistanceKm = booking.ActualDistanceKm,
            ActualFare = booking.ActualFare,
            TaxAmount = booking.TaxAmount,
            FinalFare = booking.FinalFare,
            PaymentAmount = booking.Payment?.Amount,
            Remarks = (string?)null
        });

        booking.ActualDistanceKm = actualDistanceKm;
        booking.ActualFare = newFare;
        booking.TaxAmount = newTax;
        booking.FinalFare = newFinalFare;
        booking.UpdatedAt = DateTime.UtcNow;
        uow.Bookings.Update(booking);

        if (booking.Payment != null)
        {
            booking.Payment.Amount = newFinalFare;
            uow.Payments.Update(booking.Payment);
        }

        var newValues = JsonSerializer.Serialize(new
        {
            ActualDistanceKm = actualDistanceKm,
            ActualFare = newFare,
            TaxAmount = newTax,
            FinalFare = newFinalFare,
            PaymentAmount = newFinalFare,
            Remarks = remarks
        });

        await uow.AuditLogs.AddAsync(new AuditLog
        {
            UserId = changedByUserId,
            Action = "DistanceUpdate",
            EntityName = "Booking",
            EntityId = bookingId,
            OldValues = oldValues,
            NewValues = newValues,
            IpAddress = ipAddress,
            CreatedAt = DateTime.UtcNow
        });

        await uow.SaveChangesAsync();
        return (true, $"Distance updated to {actualDistanceKm:F1} km. Recalculated fare: ₹{newFinalFare:F2}");
    }

    public async Task<(bool Success, string Message)> UpdatePaymentAsync(
        int bookingId, PaymentMethod method, decimal paidAmount,
        string? transactionReference, string? notes, PaymentStatus? forceStatus,
        int changedByUserId, string? ipAddress = null)
    {
        var booking = await uow.Bookings.Query()
            .Include(b => b.Payment)
            .FirstOrDefaultAsync(b => b.Id == bookingId);

        if (booking == null) return (false, "Booking not found.");
        if (paidAmount < 0) return (false, "Paid amount cannot be negative.");

        var totalFare = booking.FinalFare ?? booking.EstimatedFare;

        var computedStatus = forceStatus ?? (paidAmount == 0
            ? PaymentStatus.Pending
            : paidAmount >= totalFare
                ? PaymentStatus.Paid
                : PaymentStatus.PartiallyPaid);

        var prevPaid = booking.Payment?.PaidAmount ?? 0m;

        string oldValues;
        int paymentId;
        if (booking.Payment == null)
        {
            oldValues = "{}";
            var payment = new Payment
            {
                BookingId = bookingId,
                Method = method,
                Status = computedStatus,
                Amount = totalFare,
                PaidAmount = paidAmount > 0 ? paidAmount : null,
                TransactionReference = string.IsNullOrWhiteSpace(transactionReference) ? null : transactionReference.Trim(),
                Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
                PaidAt = computedStatus is PaymentStatus.Paid or PaymentStatus.PartiallyPaid ? DateTime.UtcNow : null,
                CreatedAt = DateTime.UtcNow
            };
            await uow.Payments.AddAsync(payment);
            await uow.SaveChangesAsync();
            paymentId = payment.Id;
        }
        else
        {
            oldValues = JsonSerializer.Serialize(new
            {
                Method = booking.Payment.Method.ToString(),
                Status = booking.Payment.Status.ToString(),
                PaidAmount = booking.Payment.PaidAmount,
                TransactionReference = booking.Payment.TransactionReference,
                Notes = booking.Payment.Notes
            });

            booking.Payment.Method = method;
            booking.Payment.Status = computedStatus;
            booking.Payment.PaidAmount = paidAmount > 0 ? paidAmount : null;
            booking.Payment.TransactionReference = string.IsNullOrWhiteSpace(transactionReference) ? null : transactionReference.Trim();
            booking.Payment.Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();

            if (computedStatus is PaymentStatus.Paid or PaymentStatus.PartiallyPaid && !booking.Payment.PaidAt.HasValue)
                booking.Payment.PaidAt = DateTime.UtcNow;
            else if (computedStatus == PaymentStatus.Pending)
                booking.Payment.PaidAt = null;

            uow.Payments.Update(booking.Payment);
            paymentId = booking.Payment.Id;
        }

        // Record each installment whenever new money is collected
        var delta = paidAmount - prevPaid;
        if (delta > 0 && computedStatus is PaymentStatus.Paid or PaymentStatus.PartiallyPaid)
        {
            await uow.PartialPaymentRecords.AddAsync(new PartialPaymentRecord
            {
                PaymentId      = paymentId,
                Amount         = delta,
                RemainingAmount = Math.Max(0, totalFare - paidAmount),
                IsFullPayment  = paidAmount >= totalFare,
                Method         = method,
                TransactionReference = string.IsNullOrWhiteSpace(transactionReference) ? null : transactionReference.Trim(),
                RecordedByUserId = changedByUserId,
                PaidAt         = DateTime.UtcNow
            });
        }

        var newValues = JsonSerializer.Serialize(new
        {
            Method = method.ToString(),
            Status = computedStatus.ToString(),
            PaidAmount = paidAmount > 0 ? (decimal?)paidAmount : null,
            TransactionReference = transactionReference,
            Notes = notes
        });

        await uow.AuditLogs.AddAsync(new AuditLog
        {
            UserId = changedByUserId,
            Action = "PaymentUpdate",
            EntityName = "Payment",
            EntityId = bookingId,
            OldValues = oldValues,
            NewValues = newValues,
            IpAddress = ipAddress,
            CreatedAt = DateTime.UtcNow
        });

        await uow.SaveChangesAsync();
        return (true, computedStatus switch
        {
            PaymentStatus.Paid          => $"Payment recorded as fully paid: ₹{paidAmount:F2}.",
            PaymentStatus.PartiallyPaid => $"Partial payment of ₹{paidAmount:F2} recorded. Balance: ₹{totalFare - paidAmount:F2}.",
            PaymentStatus.Refunded      => "Payment marked as refunded.",
            PaymentStatus.Failed        => "Payment marked as failed.",
            _                           => "Payment details updated."
        });
    }

    public async Task<IEnumerable<AuditLog>> GetBookingAuditLogsAsync(int bookingId) =>
        await uow.AuditLogs.Query()
            .AsNoTracking()
            .Where(a => a.EntityId == bookingId
                && (a.EntityName == "Booking" || a.EntityName == "Payment"))
            .Include(a => a.User)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();

    public async Task<(bool Success, string Message)> SubmitReviewAsync(
        int bookingId, int customerId, int rating, string? comment)
    {
        var booking = await uow.Bookings.Query()
            .Include(b => b.Review)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.CustomerId == customerId);

        if (booking == null) return (false, "Booking not found.");
        if (booking.Status != BookingStatus.Completed) return (false, "Can only review completed bookings.");
        if (booking.Review != null) return (false, "Review already submitted.");
        if (!booking.DriverId.HasValue) return (false, "No driver assigned.");

        var review = new Review
        {
            BookingId = bookingId,
            CustomerId = customerId,
            DriverId = booking.DriverId.Value,
            Rating = rating,
            Comment = comment
        };
        await uow.Reviews.AddAsync(review);

        var driver = await uow.Drivers.GetByIdAsync(booking.DriverId.Value);
        if (driver != null)
        {
            driver.TotalRatings++;
            driver.Rating = ((driver.Rating * (driver.TotalRatings - 1)) + rating) / driver.TotalRatings;
            uow.Drivers.Update(driver);
        }

        await uow.SaveChangesAsync();
        return (true, "Thank you for your review!");
    }

    public async Task<(bool Success, string Message)> AddExtraChargeAsync(
        int bookingId, ExtraChargeType type, string? description, decimal amount,
        int changedByUserId, string? ipAddress = null)
    {
        if (amount <= 0) return (false, "Amount must be greater than 0.");

        var booking = await uow.Bookings.Query()
            .Include(b => b.Payment)
            .FirstOrDefaultAsync(b => b.Id == bookingId);

        if (booking == null) return (false, "Booking not found.");

        var charge = new ExtraCharge
        {
            BookingId = bookingId,
            Type = type,
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            Amount = Math.Round(amount, 2),
            CreatedAt = DateTime.UtcNow
        };
        await uow.ExtraCharges.AddAsync(charge);

        var baseFare = booking.FinalFare ?? booking.EstimatedFare;
        var newFinalFare = baseFare + charge.Amount;
        booking.FinalFare = newFinalFare;
        booking.UpdatedAt = DateTime.UtcNow;
        uow.Bookings.Update(booking);

        if (booking.Payment != null)
        {
            booking.Payment.Amount = newFinalFare;
            uow.Payments.Update(booking.Payment);
        }

        await uow.AuditLogs.AddAsync(new AuditLog
        {
            UserId = changedByUserId,
            Action = "AddExtraCharge",
            EntityName = "Booking",
            EntityId = bookingId,
            OldValues = JsonSerializer.Serialize(new { FinalFare = baseFare }),
            NewValues = JsonSerializer.Serialize(new { Type = type.ToString(), Description = description, Amount = charge.Amount, FinalFare = newFinalFare }),
            IpAddress = ipAddress,
            CreatedAt = DateTime.UtcNow
        });

        await uow.SaveChangesAsync();
        return (true, $"{type} charge of ₹{charge.Amount:F2} added.");
    }

    public async Task<(bool Success, string Message)> RemoveExtraChargeAsync(
        int bookingId, int extraChargeId, int changedByUserId, string? ipAddress = null)
    {
        var charge = await uow.ExtraCharges.Query()
            .FirstOrDefaultAsync(e => e.Id == extraChargeId && e.BookingId == bookingId);

        if (charge == null) return (false, "Charge not found.");

        var booking = await uow.Bookings.Query()
            .Include(b => b.Payment)
            .FirstOrDefaultAsync(b => b.Id == bookingId);

        if (booking == null) return (false, "Booking not found.");

        uow.ExtraCharges.Remove(charge);

        var newFinalFare = (booking.FinalFare ?? booking.EstimatedFare) - charge.Amount;
        booking.FinalFare = newFinalFare;
        booking.UpdatedAt = DateTime.UtcNow;
        uow.Bookings.Update(booking);

        if (booking.Payment != null)
        {
            booking.Payment.Amount = newFinalFare;
            uow.Payments.Update(booking.Payment);
        }

        await uow.AuditLogs.AddAsync(new AuditLog
        {
            UserId = changedByUserId,
            Action = "RemoveExtraCharge",
            EntityName = "Booking",
            EntityId = bookingId,
            OldValues = JsonSerializer.Serialize(new { Type = charge.Type.ToString(), Amount = charge.Amount }),
            NewValues = JsonSerializer.Serialize(new { FinalFare = newFinalFare }),
            IpAddress = ipAddress,
            CreatedAt = DateTime.UtcNow
        });

        await uow.SaveChangesAsync();
        return (true, $"{charge.Type} charge of ₹{charge.Amount:F2} removed.");
    }

    private static string GenerateBookingNumber() =>
        $"BMC{DateTime.UtcNow:yyyyMMddHHmmss}{Random.Shared.Next(100, 999)}";
}
