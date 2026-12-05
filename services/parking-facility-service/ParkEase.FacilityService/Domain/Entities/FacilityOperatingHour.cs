namespace ParkEase.FacilityService.Domain.Entities;

/// <summary>Represents opening and closing hours for a specific day of the week.</summary>
public class FacilityOperatingHour
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid FacilityId { get; set; }

    public DayOfWeek DayOfWeek { get; set; }
    public TimeSpan OpenTime { get; set; }
    public TimeSpan CloseTime { get; set; }
    public bool IsClosed { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ParkingFacility Facility { get; set; } = null!;
}
