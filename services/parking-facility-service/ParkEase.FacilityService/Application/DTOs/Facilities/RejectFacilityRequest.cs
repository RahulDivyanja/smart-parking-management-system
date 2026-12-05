using System.ComponentModel.DataAnnotations;

namespace ParkEase.FacilityService.Application.DTOs.Facilities;

public class RejectFacilityRequest
{
    [Required]
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;
}
