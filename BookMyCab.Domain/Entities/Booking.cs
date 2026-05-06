using BookMyCab.Domain.Enums;

namespace BookMyCab.Domain.Entities;

public class Booking
{
    public int Id { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public int? DriverId { get; set; }
    public int CabTypeId { get; set; }
    public int? RentalPackageId { get; set; }
    public int? CouponId { get; set; }

    public BookingType BookingType { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.Pending;

    public string PickupAddress { get; set; } = string.Empty;
    public double PickupLatitude { get; set; }
    public double PickupLongitude { get; set; }
    public string? DropAddress { get; set; }
    public double? DropLatitude { get; set; }
    public double? DropLongitude { get; set; }

    public DateTime ScheduledAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancellationReason { get; set; }

    public double? EstimatedDistanceKm { get; set; }
    public double? ActualDistanceKm { get; set; }
    public int PassengerCount { get; set; } = 1;
    public string? SpecialInstructions { get; set; }

    public string? PassengerName { get; set; }
    public string? PassengerMobile { get; set; }
    public string? PassengerEmail { get; set; }

    public bool IsAcRequired { get; set; }

    public decimal EstimatedFare { get; set; }
    public decimal? ActualFare { get; set; }
    public decimal? DiscountAmount { get; set; }
    public decimal? TaxAmount { get; set; }
    public decimal? FinalFare { get; set; }

    public Guid? GroupBookingId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public User Customer { get; set; } = null!;
    public Driver? Driver { get; set; }
    public CabType CabType { get; set; } = null!;
    public RentalPackage? RentalPackage { get; set; }
    public Coupon? Coupon { get; set; }
    public Payment? Payment { get; set; }
    public ICollection<BookingStatusHistory> StatusHistory { get; set; } = new List<BookingStatusHistory>();
    public ICollection<ExtraCharge> ExtraCharges { get; set; } = new List<ExtraCharge>();
    public Review? Review { get; set; }
}
