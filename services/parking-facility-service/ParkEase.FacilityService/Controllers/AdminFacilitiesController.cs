using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkEase.FacilityService.Application.DTOs.Common;
using ParkEase.FacilityService.Application.DTOs.Facilities;
using ParkEase.FacilityService.Application.Interfaces;
using ParkEase.FacilityService.Domain.Constants;

namespace ParkEase.FacilityService.Controllers;

[ApiController]
[Route("api/v1/admin/facilities")]
[Authorize(Roles = Roles.Admin)]
public class AdminFacilitiesController : ControllerBase
{
    private readonly IFacilityService _facilityService;

    public AdminFacilitiesController(IFacilityService facilityService)
    {
        _facilityService = facilityService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? status = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
    {
        var result = await _facilityService.GetAllFacilitiesForAdminAsync(status, page, pageSize, ct);
        return Ok(ApiResponse<PagedResponse<FacilityResponse>>.Ok(result));
    }

    [HttpGet("pending")]
    public async Task<IActionResult> GetPending([FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
    {
        var result = await _facilityService.GetPendingFacilitiesAsync(page, pageSize, ct);
        return Ok(ApiResponse<PagedResponse<FacilityResponse>>.Ok(result));
    }

    [HttpPut("{id:guid}/approve")]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct)
    {
        var adminId = GetAdminId();
        var facility = await _facilityService.ApproveFacilityAsync(id, adminId, ct);
        return Ok(ApiResponse<FacilityResponse>.Ok(facility, "Parking facility approved."));
    }

    [HttpPut("{id:guid}/reject")]
    public async Task<IActionResult> Reject(Guid id, [FromBody] RejectFacilityRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
            return BadRequest(ApiResponse.Fail("Validation failed.", errors));
        }

        var adminId = GetAdminId();
        var facility = await _facilityService.RejectFacilityAsync(id, adminId, request, ct);
        return Ok(ApiResponse<FacilityResponse>.Ok(facility, "Parking facility rejected."));
    }

    private string GetAdminId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? User.FindFirstValue("sub")
        ?? throw new UnauthorizedAccessException("Admin identifier claim is missing.");
}
