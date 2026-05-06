using System.ComponentModel.DataAnnotations;
using BookMyCab.Domain.Entities;
using BookMyCab.Domain.Enums;

namespace BookMyCab.Web.ViewModels;

public class CabTypeViewModel
{
    public int Id { get; set; }

    [Required, StringLength(50)]
    public string Name { get; set; } = string.Empty;

    [StringLength(200)]
    public string Description { get; set; } = string.Empty;

    [Required, Range(1, 10)]
    public int Capacity { get; set; }

    [Required, Range(0, 10000), Display(Name = "Base Fare (₹)")]
    public decimal BaseFare { get; set; }

    [Required, Range(0, 1000), Display(Name = "Per Km Rate (₹)")]
    public decimal PerKmRate { get; set; }

    [Required, Range(0, 100), Display(Name = "Per Minute Rate (₹)")]
    public decimal PerMinuteRate { get; set; }

    [Required, Range(0, 10000), Display(Name = "Minimum Fare (₹)")]
    public decimal MinimumFare { get; set; }

    [Required, Range(0, 100), Display(Name = "Night Surcharge (%)")]
    public decimal NightSurchargePercent { get; set; } = 0;

    [Required, Range(0, 500), Display(Name = "Waiting Charge/Min (₹)")]
    public decimal WaitingChargePerMinute { get; set; } = 0;

    [Display(Name = "Icon Class")]
    public string? IconClass { get; set; }

    [Display(Name = "AC")]
    public bool IsAC { get; set; } = true;

    [Display(Name = "Wi-Fi")]
    public bool HasWifi { get; set; }

    [Display(Name = "Charging Port")]
    public bool HasCharging { get; set; }

    [Display(Name = "Music System")]
    public bool HasMusic { get; set; }

    [Display(Name = "Airbags")]
    public bool HasAirbags { get; set; }

    [Display(Name = "GPS Tracking")]
    public bool HasGPS { get; set; }

    [Display(Name = "First Aid Kit")]
    public bool HasFirstAid { get; set; }

    [Display(Name = "Bottled Water")]
    public bool HasBottledWater { get; set; }

    [Display(Name = "Tissue Box")]
    public bool HasTissueBox { get; set; }

    [Display(Name = "Luggage Space")]
    public bool HasLuggage { get; set; }

    [Display(Name = "Sunshade")]
    public bool HasSunshade { get; set; }

    [Display(Name = "Cashless Payment")]
    public bool HasCashlessPayment { get; set; }

    [Display(Name = "Pets Allowed")]
    public bool AllowsPets { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;
}

public class RentalPackageViewModel
{
    public int Id { get; set; }

    [Required, Display(Name = "Cab Type")]
    public int CabTypeId { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, Display(Name = "Package Type")]
    public RentalPackageType PackageType { get; set; }

    [Required, Range(1, 365), Display(Name = "Duration (hours/days)")]
    public int Duration { get; set; }

    [Required, Range(1, 10000), Display(Name = "Included Km")]
    public int IncludedKm { get; set; }

    [Required, Range(0, 100000), Display(Name = "Price (₹)")]
    public decimal Price { get; set; }

    [Required, Range(0, 1000), Display(Name = "Extra Km Rate (₹)")]
    public decimal ExtraKmRate { get; set; }

    [Required, Range(0, 1000), Display(Name = "Extra Hour Rate (₹)")]
    public decimal ExtraHourRate { get; set; }

    public bool IsActive { get; set; } = true;
    public IEnumerable<CabType> CabTypes { get; set; } = new List<CabType>();
}

public class CouponViewModel
{
    public int Id { get; set; }

    [Required, StringLength(30), Display(Name = "Coupon Code")]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string Description { get; set; } = string.Empty;

    [Display(Name = "Is Percentage?")]
    public bool IsPercentage { get; set; }

    [Required, Range(0.01, 100000), Display(Name = "Discount Value")]
    public decimal DiscountValue { get; set; }

    [Display(Name = "Max Discount Amount (₹)")]
    public decimal? MaxDiscountAmount { get; set; }

    [Required, Display(Name = "Minimum Order (₹)")]
    public decimal MinOrderAmount { get; set; }

    [Display(Name = "Usage Limit")]
    public int? UsageLimit { get; set; }

    [Required, DataType(DataType.Date), Display(Name = "Valid From")]
    public DateTime ValidFrom { get; set; } = DateTime.Today;

    [Required, DataType(DataType.Date), Display(Name = "Valid To")]
    public DateTime ValidTo { get; set; } = DateTime.Today.AddMonths(3);

    public bool IsActive { get; set; } = true;
}

public class ReportFilterViewModel
{
    [Required, DataType(DataType.Date), Display(Name = "From Date")]
    public DateTime From { get; set; } = DateTime.Today.AddDays(-30);

    [Required, DataType(DataType.Date), Display(Name = "To Date")]
    public DateTime To { get; set; } = DateTime.Today;

    public IEnumerable<object> Results { get; set; } = new List<object>();
}

public class TourPackageViewModel
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(300), Display(Name = "Short Description")]
    public string ShortDescription { get; set; } = string.Empty;

    [StringLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Display(Name = "Highlights (pipe-separated)")]
    public string Highlights { get; set; } = string.Empty;

    [Display(Name = "Covered Places (pipe-separated)")]
    public string CoveredPlaces { get; set; } = string.Empty;

    [Required, Range(0, 100000), Display(Name = "Base Price (₹)")]
    public decimal BasePrice { get; set; }

    [Required, Range(1, 168), Display(Name = "Duration (hours)")]
    public int DurationHours { get; set; }

    [Required, Range(1, 50), Display(Name = "Max Passengers")]
    public int MaxPassengers { get; set; }

    [Display(Name = "Image URL")]
    public string? ImageUrl { get; set; }

    [Display(Name = "Icon Class")]
    public string? IconClass { get; set; }

    public bool IsActive { get; set; } = true;

    [Display(Name = "Sort Order")]
    public int SortOrder { get; set; }
}

public class ServiceOfferingViewModel
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(300), Display(Name = "Short Description")]
    public string ShortDescription { get; set; } = string.Empty;

    [StringLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Display(Name = "Features (pipe-separated)")]
    public string Features { get; set; } = string.Empty;

    [Required, StringLength(100), Display(Name = "Icon Class")]
    public string IconClass { get; set; } = string.Empty;

    [Display(Name = "Gradient Style (CSS)")]
    public string GradientStyle { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    [Display(Name = "Sort Order")]
    public int SortOrder { get; set; }
}

public class AdminExtraChargeInputItem
{
    public ExtraChargeType Type { get; set; }
    public string? Description { get; set; }
    public decimal Amount { get; set; }
}

public class AdminCustomBookingViewModel
{
    // Customer
    [Required, Display(Name = "Customer")]
    public int CustomerId { get; set; }

    // Route
    [Required, StringLength(300), Display(Name = "Pickup Address")]
    public string PickupAddress { get; set; } = string.Empty;

    [StringLength(300), Display(Name = "Drop Address")]
    public string? DropAddress { get; set; }

    // Schedule
    [Required, Display(Name = "Pickup Date & Time")]
    public DateTime ScheduledAt { get; set; } = DateTime.Now.AddHours(1);

    // Cab & type
    [Required, Display(Name = "Cab Type")]
    public int CabTypeId { get; set; }

    [Display(Name = "Booking Type")]
    public BookingType BookingType { get; set; } = BookingType.OneWay;

    // Passengers
    [Range(1, 100), Display(Name = "Passengers")]
    public int PassengerCount { get; set; } = 1;

    [Display(Name = "AC Required")]
    public bool IsAcRequired { get; set; }

    // Pricing — all manually controlled by admin
    [Range(0, 99999), Display(Name = "Distance (km)")]
    public double DistanceKm { get; set; }

    [Required, Range(0, 9999999), Display(Name = "Base Fare (₹)")]
    public decimal BaseFare { get; set; }

    [Range(0, 100), Display(Name = "Tax %")]
    public decimal TaxPercent { get; set; } = 5;

    [Range(0, 9999999), Display(Name = "Tax Amount (₹)")]
    public decimal TaxAmount { get; set; }

    [Range(0, 9999999), Display(Name = "Discount (₹)")]
    public decimal DiscountAmount { get; set; }

    // Extra charges rows (JSON-encoded from JS, parsed on POST)
    public string ExtraChargesJson { get; set; } = "[]";

    // Payment
    [Display(Name = "Payment Method")]
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;

    // Passenger details
    [StringLength(100), Display(Name = "Passenger Name")]
    public string? PassengerName { get; set; }

    [StringLength(10), RegularExpression(@"^\d{10}$", ErrorMessage = "Must be 10 digits")]
    [Display(Name = "Passenger Mobile")]
    public string? PassengerMobile { get; set; }

    [StringLength(60), EmailAddress, Display(Name = "Passenger Email")]
    public string? PassengerEmail { get; set; }

    [StringLength(500), Display(Name = "Notes / Instructions")]
    public string? Notes { get; set; }

    // Optional driver assignment
    [Display(Name = "Assign Driver")]
    public int? DriverId { get; set; }

    // Dropdowns (populated by controller)
    public IEnumerable<User> Customers { get; set; } = new List<User>();
    public IEnumerable<CabType> CabTypes { get; set; } = new List<CabType>();
    public IEnumerable<Driver> Drivers { get; set; } = new List<Driver>();
}

public class AdminDashboardViewModel
{
    public int TotalBookings { get; set; }
    public int TodayBookings { get; set; }
    public int ActiveDrivers { get; set; }
    public int PendingApprovals { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal TodayRevenue { get; set; }
    public IEnumerable<string> BookingChartLabels { get; set; } = new List<string>();
    public IEnumerable<int> BookingChartData { get; set; } = new List<int>();
}
