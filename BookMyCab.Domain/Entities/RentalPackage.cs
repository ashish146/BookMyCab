using BookMyCab.Domain.Enums;

namespace BookMyCab.Domain.Entities;

public class RentalPackage
{
    public int Id { get; set; }
    public int CabTypeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public RentalPackageType PackageType { get; set; }
    public int Duration { get; set; }
    public int IncludedKm { get; set; }
    public decimal Price { get; set; }
    public decimal ExtraKmRate { get; set; }
    public decimal ExtraHourRate { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public CabType CabType { get; set; } = null!;
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}
