using BookMyCab.Domain.Enums;

namespace BookMyCab.Domain.Entities;

public class PartialPaymentRecord
{
    public int Id { get; set; }
    public int PaymentId { get; set; }
    public decimal Amount { get; set; }
    public decimal RemainingAmount { get; set; }
    public bool IsFullPayment { get; set; }
    public PaymentMethod Method { get; set; }
    public string? TransactionReference { get; set; }
    public int? RecordedByUserId { get; set; }
    public DateTime PaidAt { get; set; } = DateTime.UtcNow;

    public Payment Payment { get; set; } = null!;
}
