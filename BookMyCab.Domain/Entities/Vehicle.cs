namespace BookMyCab.Domain.Entities;

public class Vehicle
{
    public int Id { get; set; }
    public int DriverId { get; set; }
    public int CabTypeId { get; set; }
    public string Make { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public string RegistrationNumber { get; set; } = string.Empty;
    public int Year { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? InsuranceExpiry { get; set; }
    public DateTime? PermitExpiry { get; set; }
    public DateTime? PollutionExpiry { get; set; }
    public DateTime? FitnessExpiry { get; set; }
    public DateTime? RCExpiry { get; set; }

    public Driver Driver { get; set; } = null!;
    public CabType CabType { get; set; } = null!;
}
