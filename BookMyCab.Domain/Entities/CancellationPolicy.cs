namespace BookMyCab.Domain.Entities;

public class CancellationPolicy
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int CancellationWindowHours { get; set; }
    public decimal RefundPercent { get; set; }
    public string? Description { get; set; }
    public bool IsDefault { get; set; } = false;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
