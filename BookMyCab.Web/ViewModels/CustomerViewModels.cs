using System.ComponentModel.DataAnnotations;
using BookMyCab.Domain.Entities;
using BookMyCab.Domain.Enums;

namespace BookMyCab.Web.ViewModels;

public class CustomerDashboardViewModel
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? ProfilePhotoPath { get; set; }
    public DateTime MemberSince { get; set; }

    public int TotalRides { get; set; }
    public int CompletedRides { get; set; }
    public int ActiveRides { get; set; }
    public int CancelledRides { get; set; }
    public decimal TotalSpend { get; set; }
    public double TotalDistanceKm { get; set; }
    public double? AverageRating { get; set; }

    public IList<Booking> RecentBookings { get; set; } = new List<Booking>();
    public IList<Booking> UpcomingBookings { get; set; } = new List<Booking>();
}

public class SavedAddressViewModel
{
    public int Id { get; set; }

    [Required, StringLength(50)]
    public string Label { get; set; } = "Home";

    [Required, StringLength(400, MinimumLength = 5)]
    [Display(Name = "Address")]
    public string AddressLine { get; set; } = string.Empty;

    public double Latitude { get; set; }
    public double Longitude { get; set; }
}

public class SavedAddressListViewModel
{
    public IList<SavedAddress> Addresses { get; set; } = new List<SavedAddress>();
    public SavedAddressViewModel Form { get; set; } = new();
}

public class CustomerDetailsViewModel
{
    public int Id { get; set; }

    [Required, StringLength(100, MinimumLength = 2)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    [Required, RegularExpression(@"^\d{10}$", ErrorMessage = "Phone must be exactly 10 digits.")]
    [Display(Name = "Phone Number")]
    public string Phone { get; set; } = string.Empty;

    public string? ProfilePhotoPath { get; set; }
    public DateTime MemberSince { get; set; }
    public bool IsActive { get; set; }

    public int TotalRides { get; set; }
    public int CompletedRides { get; set; }
    public decimal TotalSpend { get; set; }
}
