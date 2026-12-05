using System.ComponentModel.DataAnnotations;

namespace ParkEase.FacilityService.Application.DTOs.Facilities;

public class FacilitySearchQuery
{
    [MaxLength(100)]
    public string? City { get; set; }

    [MaxLength(150)]
    public string? Search { get; set; }

    [Range(-90.0, 90.0)]
    public decimal? Latitude { get; set; }

    [Range(-180.0, 180.0)]
    public decimal? Longitude { get; set; }

    [Range(0.1, 500.0)]
    public double? RadiusKm { get; set; }

    [Range(0.0, 10000.0)]
    public decimal? MinRate { get; set; }

    [Range(0.0, 10000.0)]
    public decimal? MaxRate { get; set; }

    [Range(0, 100000)]
    public int? MinAvailableSpaces { get; set; }

    public bool? OpenNow { get; set; }

    public string SortBy { get; set; } = "createdAt";
    public string SortOrder { get; set; } = "desc";

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 10;
}
