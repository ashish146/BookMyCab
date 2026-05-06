using BookMyCab.Domain.Enums;

namespace BookMyCab.Domain.Entities;

public class Driver
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string LicenseNumber { get; set; } = string.Empty;
    public DateTime? LicenseExpiry { get; set; }
    public string? ProfilePhotoPath { get; set; }
    public DriverStatus Status { get; set; } = DriverStatus.Pending;
    public OnlineStatus OnlineStatus { get; set; } = OnlineStatus.Offline;
    public decimal TotalEarnings { get; set; }
    public double Rating { get; set; }
    public int TotalRatings { get; set; }
    public double? CurrentLatitude { get; set; }
    public double? CurrentLongitude { get; set; }
    public string? AdminRemarks { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ApprovedAt { get; set; }

    public User User { get; set; } = null!;
    public Vehicle? Vehicle { get; set; }
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public ICollection<Document> Documents { get; set; } = new List<Document>();
    public ICollection<Review> ReviewsReceived { get; set; } = new List<Review>();
}
