namespace ParkEase.FacilityService.Application.DTOs.Rates;

public class RateResponse
{
    public Guid Id { get; set; }
    public Guid FacilityId { get; set; }
    public decimal HourlyRate { get; set; }
    public string Currency { get; set; } = "USD";
    public decimal? DailyMaxRate { get; set; }
    public bool IsActive { get; set; }
    public DateTime UpdatedAt { get; set; }
}
