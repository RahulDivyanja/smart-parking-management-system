namespace ParkEase.FacilityService.Application.DTOs.OperatingHours;

public class OperatingHourDto
{
    public DayOfWeek DayOfWeek { get; set; }
    public TimeSpan OpenTime { get; set; }
    public TimeSpan CloseTime { get; set; }
    public bool IsClosed { get; set; }
}
