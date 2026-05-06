using BookMyCab.Domain.Enums;

namespace BookMyCab.Domain.Entities;

public class Dispute
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public int RaisedByUserId { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DisputeStatus Status { get; set; } = DisputeStatus.Open;
    public string? AdminNote { get; set; }
    public int? ResolvedByAdminId { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public string? Resolution { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public Booking Booking { get; set; } = null!;
    public User RaisedByUser { get; set; } = null!;
}
