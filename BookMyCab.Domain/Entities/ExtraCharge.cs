using BookMyCab.Domain.Enums;

namespace BookMyCab.Domain.Entities;

public class ExtraCharge
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public ExtraChargeType Type { get; set; }
    public string? Description { get; set; }
    public decimal Amount { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Booking Booking { get; set; } = null!;
}
