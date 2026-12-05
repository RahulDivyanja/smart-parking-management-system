using ParkEase.FacilityService.Application.DTOs.OperatingHours;

namespace ParkEase.FacilityService.Application.DTOs.Facilities;

public class FacilityResponse
{
    public Guid Id { get; set; }
    public string OwnerId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public string ContactPhone { get; set; } = string.Empty;
    public string ContactEmail { get; set; } = string.Empty;

    public int TotalCapacity { get; set; }
    public int AvailableSpaces { get; set; }
    public decimal HourlyRate { get; set; }
    public string Currency { get; set; } = "USD";
    public decimal? DailyMaxRate { get; set; }

    public string ApprovalStatus { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string? RejectionReason { get; set; }
    public double? DistanceKm { get; set; }

    public IReadOnlyList<OperatingHourDto> OperatingHours { get; set; } = Array.Empty<OperatingHourDto>();
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
