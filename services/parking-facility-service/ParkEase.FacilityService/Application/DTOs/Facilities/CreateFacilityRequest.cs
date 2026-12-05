using System.ComponentModel.DataAnnotations;
using ParkEase.FacilityService.Application.DTOs.OperatingHours;

namespace ParkEase.FacilityService.Application.DTOs.Facilities;

public class CreateFacilityRequest
{
    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    [MaxLength(300)]
    public string Address { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string City { get; set; } = string.Empty;

    [Range(-90.0, 90.0)]
    public decimal Latitude { get; set; }

    [Range(-180.0, 180.0)]
    public decimal Longitude { get; set; }

    [Required]
    [Phone]
    [MaxLength(30)]
    public string ContactPhone { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string ContactEmail { get; set; } = string.Empty;

    [Range(1, 100000)]
    public int TotalCapacity { get; set; }

    [Range(0.0, 10000.0)]
    public decimal HourlyRate { get; set; }

    [MaxLength(10)]
    public string Currency { get; set; } = "USD";

    [Range(0.0, 100000.0)]
    public decimal? DailyMaxRate { get; set; }

    public List<OperatingHourDto> OperatingHours { get; set; } = new();
}
