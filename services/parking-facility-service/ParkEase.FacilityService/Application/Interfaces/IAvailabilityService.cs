using ParkEase.FacilityService.Application.DTOs.Availability;

namespace ParkEase.FacilityService.Application.Interfaces;

public interface IAvailabilityService
{
    Task<AvailabilityResponse> GetAvailabilityAsync(Guid facilityId, CancellationToken ct = default);
    Task<AvailabilityResponse> UpdateAvailabilityAsync(Guid facilityId, string ownerId, UpdateAvailabilityRequest request, CancellationToken ct = default);
}
