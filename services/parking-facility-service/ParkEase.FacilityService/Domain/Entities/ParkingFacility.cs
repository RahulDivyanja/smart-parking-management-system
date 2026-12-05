using ParkEase.FacilityService.Domain.Enums;

namespace ParkEase.FacilityService.Domain.Entities;

/// <summary>Represents a parking facility registered by a ParkingOwner.</summary>
public class ParkingFacility
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Reference to the owner UserId in ParkEase.AuthService (no cross-service DB FK).</summary>
    public string OwnerId { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public string ContactPhone { get; set; } = string.Empty;
    public string ContactEmail { get; set; } = string.Empty;

    public ApprovalStatus ApprovalStatus { get; set; } = ApprovalStatus.Pending;
    public bool IsActive { get; set; } = true;
    public string? RejectionReason { get; set; }
    public string? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ParkingAvailability? Availability { get; set; }
    public ICollection<ParkingRate> Rates { get; set; } = new List<ParkingRate>();
    public ICollection<FacilityOperatingHour> OperatingHours { get; set; } = new List<FacilityOperatingHour>();
}
