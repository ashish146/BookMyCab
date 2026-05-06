namespace BookMyCab.Domain.Entities;

public class CabType
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public decimal BaseFare { get; set; }
    public decimal PerKmRate { get; set; }
    public decimal PerMinuteRate { get; set; }
    public decimal MinimumFare { get; set; }
    public string? IconClass { get; set; }
    public bool IsAC { get; set; } = true;
    public bool HasWifi { get; set; }
    public bool HasCharging { get; set; }
    public bool HasMusic { get; set; }
    public bool HasAirbags { get; set; }
    public bool HasGPS { get; set; }
    public bool HasFirstAid { get; set; }
    public bool HasBottledWater { get; set; }
    public bool HasTissueBox { get; set; }
    public bool HasLuggage { get; set; }
    public bool HasSunshade { get; set; }
    public bool HasCashlessPayment { get; set; }
    public bool AllowsPets { get; set; }
    public decimal NightSurchargePercent { get; set; } = 0;
    public decimal WaitingChargePerMinute { get; set; } = 0;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public ICollection<RentalPackage> RentalPackages { get; set; } = new List<RentalPackage>();
}
