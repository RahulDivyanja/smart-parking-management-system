namespace ParkEase.FacilityService.Application.DTOs.Availability;

public class AvailabilityResponse
{
    public Guid FacilityId { get; set; }
    public int TotalCapacity { get; set; }
    public int AvailableSpaces { get; set; }
    public int OccupiedSpaces => Math.Max(0, TotalCapacity - AvailableSpaces);
    public DateTime UpdatedAt { get; set; }
}
