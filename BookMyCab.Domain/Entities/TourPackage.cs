namespace BookMyCab.Domain.Entities;

public class TourPackage
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ShortDescription { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Highlights { get; set; } = string.Empty;   // pipe-separated
    public string CoveredPlaces { get; set; } = string.Empty; // pipe-separated
    public decimal BasePrice { get; set; }
    public int DurationHours { get; set; }
    public int MaxPassengers { get; set; }
    public string? ImageUrl { get; set; }
    public string? IconClass { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
