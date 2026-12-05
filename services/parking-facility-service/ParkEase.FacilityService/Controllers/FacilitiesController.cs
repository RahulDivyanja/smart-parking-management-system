using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkEase.FacilityService.Application.DTOs.Availability;
using ParkEase.FacilityService.Application.DTOs.Common;
using ParkEase.FacilityService.Application.DTOs.Facilities;
using ParkEase.FacilityService.Application.DTOs.OperatingHours;
using ParkEase.FacilityService.Application.DTOs.Rates;
using ParkEase.FacilityService.Application.Interfaces;
using ParkEase.FacilityService.Domain.Constants;

namespace ParkEase.FacilityService.Controllers;

[ApiController]
[Route("api/v1/facilities")]
public class FacilitiesController : ControllerBase
{
    private readonly IFacilityService _facilityService;
    private readonly IAvailabilityService _availabilityService;

    public FacilitiesController(IFacilityService facilityService, IAvailabilityService availabilityService)
    {
        _facilityService = facilityService;
        _availabilityService = availabilityService;
    }

    [HttpPost]
    [Authorize(Roles = Roles.ParkingOwner)]
    public async Task<IActionResult> Create([FromBody] CreateFacilityRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", GetModelErrors()));

        var ownerId = GetUserId();
        var created = await _facilityService.CreateFacilityAsync(ownerId, request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, ApiResponse<FacilityResponse>.Ok(created, "Parking facility registered and pending approval."));
    }

    [HttpGet]
    [HttpGet("search")]
    [AllowAnonymous]
    public async Task<IActionResult> Search([FromQuery] FacilitySearchQuery query, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", GetModelErrors()));

        var result = await _facilityService.SearchFacilitiesAsync(query, ct);
        return Ok(ApiResponse<PagedResponse<FacilityResponse>>.Ok(result));
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var requesterId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var isAdmin = User.IsInRole(Roles.Admin);
        var facility = await _facilityService.GetFacilityByIdAsync(id, requesterId, isAdmin, ct);
        return Ok(ApiResponse<FacilityResponse>.Ok(facility));
    }

    [HttpGet("my")]
    [Authorize(Roles = Roles.ParkingOwner)]
    public async Task<IActionResult> GetMyFacilities([FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
    {
        var ownerId = GetUserId();
        var result = await _facilityService.GetFacilitiesByOwnerAsync(ownerId, page, pageSize, ct);
        return Ok(ApiResponse<PagedResponse<FacilityResponse>>.Ok(result));
    }

    [HttpGet("owner/{ownerId}")]
    [Authorize(Roles = $"{Roles.ParkingOwner},{Roles.Admin}")]
    public async Task<IActionResult> GetByOwner(string ownerId, [FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
    {
        var requesterId = GetUserId();
        if (!User.IsInRole(Roles.Admin) && !string.Equals(requesterId, ownerId, StringComparison.Ordinal))
            throw new UnauthorizedAccessException("You can only view your own facilities.");

        var result = await _facilityService.GetFacilitiesByOwnerAsync(ownerId, page, pageSize, ct);
        return Ok(ApiResponse<PagedResponse<FacilityResponse>>.Ok(result));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = Roles.ParkingOwner)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateFacilityRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", GetModelErrors()));

        var ownerId = GetUserId();
        var updated = await _facilityService.UpdateFacilityAsync(id, ownerId, request, ct);
        return Ok(ApiResponse<FacilityResponse>.Ok(updated, "Parking facility updated."));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = $"{Roles.ParkingOwner},{Roles.Admin}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var requesterId = GetUserId();
        var isAdmin = User.IsInRole(Roles.Admin);
        await _facilityService.DeleteFacilityAsync(id, requesterId, isAdmin, ct);
        return Ok(ApiResponse.Ok("Parking facility deactivated."));
    }

    [HttpGet("{id:guid}/availability")]
    [AllowAnonymous]
    public async Task<IActionResult> GetAvailability(Guid id, CancellationToken ct)
    {
        var availability = await _availabilityService.GetAvailabilityAsync(id, ct);
        return Ok(ApiResponse<AvailabilityResponse>.Ok(availability));
    }

    [HttpPut("{id:guid}/availability")]
    [Authorize(Roles = Roles.ParkingOwner)]
    public async Task<IActionResult> UpdateAvailability(Guid id, [FromBody] UpdateAvailabilityRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", GetModelErrors()));

        var ownerId = GetUserId();
        var availability = await _availabilityService.UpdateAvailabilityAsync(id, ownerId, request, ct);
        return Ok(ApiResponse<AvailabilityResponse>.Ok(availability, "Parking availability updated."));
    }

    [HttpGet("{id:guid}/rates")]
    [AllowAnonymous]
    public async Task<IActionResult> GetRates(Guid id, CancellationToken ct)
    {
        var rates = await _facilityService.GetRatesAsync(id, ct);
        return Ok(ApiResponse<RateResponse>.Ok(rates));
    }

    [HttpPut("{id:guid}/rates")]
    [Authorize(Roles = Roles.ParkingOwner)]
    public async Task<IActionResult> UpdateRates(Guid id, [FromBody] UpdateRateRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", GetModelErrors()));

        var ownerId = GetUserId();
        var rates = await _facilityService.UpdateRatesAsync(id, ownerId, request, ct);
        return Ok(ApiResponse<RateResponse>.Ok(rates, "Parking rates updated."));
    }

    [HttpGet("{id:guid}/operating-hours")]
    [AllowAnonymous]
    public async Task<IActionResult> GetOperatingHours(Guid id, CancellationToken ct)
    {
        var hours = await _facilityService.GetOperatingHoursAsync(id, ct);
        return Ok(ApiResponse<IReadOnlyList<OperatingHourDto>>.Ok(hours));
    }

    [HttpPut("{id:guid}/operating-hours")]
    [Authorize(Roles = Roles.ParkingOwner)]
    public async Task<IActionResult> UpdateOperatingHours(Guid id, [FromBody] UpdateOperatingHoursRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", GetModelErrors()));

        var ownerId = GetUserId();
        var hours = await _facilityService.UpdateOperatingHoursAsync(id, ownerId, request, ct);
        return Ok(ApiResponse<IReadOnlyList<OperatingHourDto>>.Ok(hours, "Operating hours updated."));
    }

    private string GetUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? User.FindFirstValue("sub")
        ?? throw new UnauthorizedAccessException("User identifier claim is missing.");

    private IEnumerable<string> GetModelErrors() =>
        ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
}
