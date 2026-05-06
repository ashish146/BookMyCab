using System.ComponentModel.DataAnnotations;
using BookMyCab.Domain.Entities;

namespace BookMyCab.Web.ViewModels;

public class AdminEditDriverViewModel
{
    public int DriverId { get; set; }

    [Required, Display(Name = "Full Name"), StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(60, ErrorMessage = "Email must be at most 60 characters."), Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required, RegularExpression(@"^\d{10}$", ErrorMessage = "Phone number must be exactly 10 digits."), Display(Name = "Phone")]
    public string Phone { get; set; } = string.Empty;

    [Required, Display(Name = "License Number"), StringLength(50)]
    public string LicenseNumber { get; set; } = string.Empty;

    [Display(Name = "License Expiry")]
    public DateTime? LicenseExpiry { get; set; }

    [Required, Display(Name = "Vehicle Make"), StringLength(50)]
    public string VehicleMake { get; set; } = string.Empty;

    [Required, Display(Name = "Vehicle Model"), StringLength(50)]
    public string VehicleModel { get; set; } = string.Empty;

    [Required, Display(Name = "Color"), StringLength(30)]
    public string VehicleColor { get; set; } = string.Empty;

    [Required, Display(Name = "Registration Number"), StringLength(20)]
    public string RegistrationNumber { get; set; } = string.Empty;

    [Required, Range(2000, 2030), Display(Name = "Year")]
    public int Year { get; set; }

    [Required, Display(Name = "Cab Type")]
    public int CabTypeId { get; set; }

    [Display(Name = "Insurance Expiry")]
    public DateTime? InsuranceExpiry { get; set; }

    [Display(Name = "PUC Expiry")]
    public DateTime? PollutionExpiry { get; set; }

    [Display(Name = "Fitness Expiry")]
    public DateTime? FitnessExpiry { get; set; }

    [Display(Name = "RC Expiry")]
    public DateTime? RCExpiry { get; set; }

    [Display(Name = "Permit Expiry")]
    public DateTime? PermitExpiry { get; set; }
}

public class DriverRegisterViewModel
{
    [Required, Display(Name = "License Number")]
    [StringLength(50)]
    public string LicenseNumber { get; set; } = string.Empty;

    [Required, Display(Name = "Vehicle Make")]
    [StringLength(50)]
    public string VehicleMake { get; set; } = string.Empty;

    [Required, Display(Name = "Vehicle Model")]
    [StringLength(50)]
    public string VehicleModel { get; set; } = string.Empty;

    [Required, Display(Name = "Vehicle Color")]
    [StringLength(30)]
    public string VehicleColor { get; set; } = string.Empty;

    [Required, Display(Name = "Registration Number")]
    [StringLength(20)]
    public string RegistrationNumber { get; set; } = string.Empty;

    [Required, Range(2000, 2030), Display(Name = "Year")]
    public int Year { get; set; } = DateTime.Now.Year;

    [Required, Display(Name = "Cab Type")]
    public int CabTypeId { get; set; }

    public IEnumerable<CabType> CabTypes { get; set; } = new List<CabType>();
}

public class EndTripViewModel
{
    [Required]
    public int BookingId { get; set; }

    [Required, Range(0.1, 10000), Display(Name = "Actual Distance (km)")]
    public double ActualKm { get; set; }
}

public class DriverDashboardViewModel
{
    public Driver? Driver { get; set; }
    public dynamic? Earnings { get; set; }
    public IEnumerable<Booking> RecentBookings { get; set; } = new List<Booking>();
    public IEnumerable<Booking> PendingRequests { get; set; } = new List<Booking>();
    public Booking? ActiveBooking { get; set; }
}

public class EditVehicleViewModel
{
    public int DriverId { get; set; }

    [Required, Display(Name = "Make"), StringLength(50)]
    public string Make { get; set; } = string.Empty;

    [Required, Display(Name = "Model"), StringLength(50)]
    public string Model { get; set; } = string.Empty;

    [Required, Display(Name = "Color"), StringLength(30)]
    public string Color { get; set; } = string.Empty;

    [Required, Display(Name = "Registration Number"), StringLength(20)]
    public string RegistrationNumber { get; set; } = string.Empty;

    [Required, Range(2000, 2030), Display(Name = "Year")]
    public int Year { get; set; }

    [Required, Display(Name = "Cab Type")]
    public int CabTypeId { get; set; }

    [Display(Name = "Insurance Expiry")]
    public DateTime? InsuranceExpiry { get; set; }

    [Display(Name = "PUC / Pollution Expiry")]
    public DateTime? PollutionExpiry { get; set; }

    [Display(Name = "Fitness Certificate Expiry")]
    public DateTime? FitnessExpiry { get; set; }

    [Display(Name = "RC Expiry")]
    public DateTime? RCExpiry { get; set; }

    [Display(Name = "Permit Expiry")]
    public DateTime? PermitExpiry { get; set; }

    public IEnumerable<CabType> CabTypes { get; set; } = new List<CabType>();
}

public class PayoutRequestViewModel
{
    [Required, Range(1, 500000, ErrorMessage = "Amount must be between ₹1 and ₹5,00,000.")]
    [Display(Name = "Amount (₹)")]
    public decimal Amount { get; set; }

    [Required, Display(Name = "Period From")]
    public DateTime PeriodFrom { get; set; } = DateTime.Today.AddMonths(-1);

    [Required, Display(Name = "Period To")]
    public DateTime PeriodTo { get; set; } = DateTime.Today;

    public decimal AvailableEarnings { get; set; }
    public IEnumerable<BookMyCab.Domain.Entities.DriverPayout> PayoutHistory { get; set; } = new List<BookMyCab.Domain.Entities.DriverPayout>();
}

public class UpdateDocumentExpiryViewModel
{
    public BookMyCab.Domain.Enums.DocumentType DocumentType { get; set; }

    [Required, Display(Name = "Expiry Date")]
    public DateTime ExpiryDate { get; set; }
}

public class UpdateProfilePhotoViewModel
{
    [Required]
    public IFormFile Photo { get; set; } = null!;
}
