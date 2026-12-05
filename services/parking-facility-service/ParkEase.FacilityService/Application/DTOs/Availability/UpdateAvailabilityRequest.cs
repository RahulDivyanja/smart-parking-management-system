using System.ComponentModel.DataAnnotations;

namespace ParkEase.FacilityService.Application.DTOs.Availability;

/// <summary>
/// Updates available parking spaces either by setting an exact value or applying a relative delta (e.g., -1 on entry, +1 on exit).
/// </summary>
public class UpdateAvailabilityRequest
{
    [Range(0, 100000)]
    public int? AvailableSpaces { get; set; }

    [Range(-100000, 100000)]
    public int? Delta { get; set; }
}
