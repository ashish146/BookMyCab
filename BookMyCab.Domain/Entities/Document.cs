using BookMyCab.Domain.Enums;

namespace BookMyCab.Domain.Entities;

public class Document
{
    public int Id { get; set; }
    public int DriverId { get; set; }
    public DocumentType DocumentType { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public bool IsVerified { get; set; }
    public bool IsRejected { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    public DateTime? VerifiedAt { get; set; }
    public DateTime? RejectedAt { get; set; }
    public string? RejectionReason { get; set; }
    public DateTime? ExpiryDate { get; set; }

    public Driver Driver { get; set; } = null!;
}
