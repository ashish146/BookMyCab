using System.ComponentModel.DataAnnotations;
using BookMyCab.Domain.Entities;
using BookMyCab.Domain.Enums;

namespace BookMyCab.Web.ViewModels;

public class BookingCreateViewModel
{
    [Required, Display(Name = "Pickup Address")]
    [StringLength(300)]
    public string PickupAddress { get; set; } = string.Empty;

    [Required]
    public double PickupLatitude { get; set; }
    [Required]
    public double PickupLongitude { get; set; }

    [Display(Name = "Drop Address")]
    [StringLength(300)]
    public string? DropAddress { get; set; }

    public double? DropLatitude { get; set; }
    public double? DropLongitude { get; set; }

    [Required, Display(Name = "Pickup Date & Time")]
    public DateTime ScheduledAt { get; set; } = DateTime.Now.AddMinutes(15);

    [Display(Name = "Cab Type")]
    public int? CabTypeId { get; set; }

    [Display(Name = "Cab Types")]
    public List<int> CabTypeIds { get; set; } = new();

    public bool IsAcRequired { get; set; } = false;

    // Per-cab AC flags, parallel to CabTypeIds (for One-Way multi-select)
    public List<bool> CabAcFlags { get; set; } = new();

    [Display(Name = "Rental Package")]
    public int? RentalPackageId { get; set; }

    [Display(Name = "Booking Type")]
    public BookingType BookingType { get; set; } = BookingType.OneWay;

    [Range(1, 100), Display(Name = "Passengers")]
    public int PassengerCount { get; set; } = 1;

    [Display(Name = "Special Instructions")]
    [StringLength(500)]
    public string? SpecialInstructions { get; set; }

    [Display(Name = "Passenger Name")]
    [StringLength(100)]
    public string? PassengerName { get; set; }

    [Display(Name = "Mobile Number")]
    [StringLength(10)]
    [RegularExpression(@"^\d{10}$", ErrorMessage = "Phone number must be exactly 10 digits.")]
    public string? PassengerMobile { get; set; }

    [Display(Name = "Email Address")]
    [StringLength(60, ErrorMessage = "Email must be at most 60 characters.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address")]
    public string? PassengerEmail { get; set; }

    [Display(Name = "Coupon Code")]
    public string? CouponCode { get; set; }

    [Display(Name = "Payment Method")]
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;

    public double? EstimatedDistanceKm { get; set; }
    public decimal EstimatedFare { get; set; }
    public decimal DiscountAmount { get; set; }

    public IEnumerable<CabType> CabTypes { get; set; } = new List<CabType>();
    public IEnumerable<RentalPackage> RentalPackages { get; set; } = new List<RentalPackage>();
}

public class FareEstimateRequest
{
    public int CabTypeId { get; set; }
    public double DistanceKm { get; set; }
    public int? RentalPackageId { get; set; }
}

public class BookingListViewModel
{
    public IEnumerable<Booking> Bookings { get; set; } = new List<Booking>();
    public string? StatusFilter { get; set; }
}

public class ReviewViewModel
{
    [Required]
    public int BookingId { get; set; }

    [Required, Range(1, 5)]
    public int Rating { get; set; }

    [StringLength(500)]
    public string? Comment { get; set; }
}

public class CancelBookingViewModel
{
    [Required]
    public int BookingId { get; set; }

    [Required, StringLength(500), Display(Name = "Reason")]
    public string Reason { get; set; } = string.Empty;
}

public class TourBookingViewModel
{
    [Required]
    public int TourPackageId { get; set; }

    public TourPackage? TourPackage { get; set; }

    [Required, StringLength(300), Display(Name = "Pickup Address")]
    public string PickupAddress { get; set; } = string.Empty;

    [Required, Display(Name = "Tour Date & Time")]
    public DateTime ScheduledAt { get; set; } = DateTime.Now.AddDays(1).Date.AddHours(7);

    [Required, Range(1, 12), Display(Name = "Number of Passengers")]
    public int PassengerCount { get; set; } = 2;

    [Required, Display(Name = "Vehicle Type")]
    public int CabTypeId { get; set; }

    [StringLength(500), Display(Name = "Special Requests")]
    public string? SpecialRequests { get; set; }

    [Display(Name = "Coupon Code")]
    public string? CouponCode { get; set; }

    [Display(Name = "Payment Method")]
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;

    public decimal EstimatedFare { get; set; }
    public decimal DiscountAmount { get; set; }

    public IEnumerable<CabType> CabTypes { get; set; } = new List<CabType>();
}
