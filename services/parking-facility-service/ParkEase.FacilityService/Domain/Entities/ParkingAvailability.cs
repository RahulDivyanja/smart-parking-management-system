namespace ParkEase.FacilityService.Domain.Entities;

/// <summary>Tracks total capacity and real-time available spaces for a parking facility.</summary>
public class ParkingAvailability
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid FacilityId { get; set; }

    public int TotalCapacity { get; set; }
    public int AvailableSpaces { get; set; }

    /// <summary>SQL Server rowversion token for optimistic concurrency control.</summary>
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ParkingFacility Facility { get; set; } = null!;
}
