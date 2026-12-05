using System.ComponentModel.DataAnnotations;

namespace ParkEase.FacilityService.Application.DTOs.OperatingHours;

public class UpdateOperatingHoursRequest
{
    [Required]
    [MinLength(1)]
    public List<OperatingHourDto> OperatingHours { get; set; } = new();
}
