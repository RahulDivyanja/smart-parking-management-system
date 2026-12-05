namespace ParkEase.FacilityService.Domain.Entities;

/// <summary>Represents hourly and daily maximum parking rates for a facility.</summary>
public class ParkingRate
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid FacilityId { get; set; }

    public decimal HourlyRate { get; set; }
    public string Currency { get; set; } = "USD";
    public decimal? DailyMaxRate { get; set; }
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ParkingFacility Facility { get; set; } = null!;
}
