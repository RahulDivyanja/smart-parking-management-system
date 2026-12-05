using ParkEase.FacilityService.Application.DTOs.Common;
using ParkEase.FacilityService.Application.DTOs.Facilities;
using ParkEase.FacilityService.Application.DTOs.OperatingHours;
using ParkEase.FacilityService.Application.DTOs.Rates;

namespace ParkEase.FacilityService.Application.Interfaces;

public interface IFacilityService
{
    Task<FacilityResponse> CreateFacilityAsync(string ownerId, CreateFacilityRequest request, CancellationToken ct = default);
    Task<FacilityResponse> GetFacilityByIdAsync(Guid id, string? requesterId, bool isAdmin, CancellationToken ct = default);
    Task<PagedResponse<FacilityResponse>> GetFacilitiesByOwnerAsync(string ownerId, int page, int pageSize, CancellationToken ct = default);
    Task<PagedResponse<FacilityResponse>> SearchFacilitiesAsync(FacilitySearchQuery query, CancellationToken ct = default);
    Task<FacilityResponse> UpdateFacilityAsync(Guid id, string ownerId, UpdateFacilityRequest request, CancellationToken ct = default);
    Task DeleteFacilityAsync(Guid id, string requesterId, bool isAdmin, CancellationToken ct = default);

    Task<RateResponse> GetRatesAsync(Guid facilityId, CancellationToken ct = default);
    Task<RateResponse> UpdateRatesAsync(Guid facilityId, string ownerId, UpdateRateRequest request, CancellationToken ct = default);

    Task<IReadOnlyList<OperatingHourDto>> GetOperatingHoursAsync(Guid facilityId, CancellationToken ct = default);
    Task<IReadOnlyList<OperatingHourDto>> UpdateOperatingHoursAsync(Guid facilityId, string ownerId, UpdateOperatingHoursRequest request, CancellationToken ct = default);

    Task<PagedResponse<FacilityResponse>> GetPendingFacilitiesAsync(int page, int pageSize, CancellationToken ct = default);
    Task<PagedResponse<FacilityResponse>> GetAllFacilitiesForAdminAsync(string? status, int page, int pageSize, CancellationToken ct = default);
    Task<FacilityResponse> ApproveFacilityAsync(Guid id, string adminUserId, CancellationToken ct = default);
    Task<FacilityResponse> RejectFacilityAsync(Guid id, string adminUserId, RejectFacilityRequest request, CancellationToken ct = default);
}
