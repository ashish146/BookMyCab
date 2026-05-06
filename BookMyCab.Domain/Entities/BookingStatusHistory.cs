using BookMyCab.Domain.Enums;

namespace BookMyCab.Domain.Entities;

public class BookingStatusHistory
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public BookingStatus Status { get; set; }
    public string? Remarks { get; set; }
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
    public int? ChangedByUserId { get; set; }

    public Booking Booking { get; set; } = null!;
}
