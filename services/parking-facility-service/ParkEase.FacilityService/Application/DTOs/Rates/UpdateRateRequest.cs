using System.ComponentModel.DataAnnotations;

namespace ParkEase.FacilityService.Application.DTOs.Rates;

public class UpdateRateRequest
{
    [Range(0.0, 10000.0)]
    public decimal HourlyRate { get; set; }

    [Required]
    [MaxLength(10)]
    public string Currency { get; set; } = "USD";

    [Range(0.0, 100000.0)]
    public decimal? DailyMaxRate { get; set; }
}
