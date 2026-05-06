using BookMyCab.Domain.Enums;

namespace BookMyCab.Domain.Entities;

public class AccountTransaction
{
    public int Id { get; set; }
    public string TransactionNumber { get; set; } = string.Empty;
    public TransactionType Type { get; set; }
    public TransactionSource Source { get; set; }
    public decimal Amount { get; set; }
    public string Description { get; set; } = string.Empty;
    public int? BookingId { get; set; }
    public string? ReferenceNumber { get; set; }
    public PaymentMethod? PaymentMethod { get; set; }
    public string? Notes { get; set; }
    public int? RecordedByUserId { get; set; }
    public int? BankAccountId { get; set; }
    public DateTime TransactionDate { get; set; }
    public DateTime CreatedAt { get; set; }

    public Booking? Booking { get; set; }
    public User? RecordedBy { get; set; }
    public BankAccount? BankAccount { get; set; }
}
