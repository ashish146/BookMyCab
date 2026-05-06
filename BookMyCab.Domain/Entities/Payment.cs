using BookMyCab.Domain.Enums;

namespace BookMyCab.Domain.Entities;

public class Payment
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public PaymentMethod Method { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public decimal Amount { get; set; }
    public decimal? PaidAmount { get; set; }
    public string? TransactionReference { get; set; }
    public string? Notes { get; set; }
    public DateTime? PaidAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Booking Booking { get; set; } = null!;
    public ICollection<PartialPaymentRecord> PartialPaymentRecords { get; set; } = new List<PartialPaymentRecord>();
}
