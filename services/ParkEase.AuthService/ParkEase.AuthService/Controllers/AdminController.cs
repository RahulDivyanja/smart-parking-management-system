using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkEase.AuthService.Application.DTOs.Common;
using ParkEase.AuthService.Application.DTOs.Users;
using ParkEase.AuthService.Application.Interfaces;
using ParkEase.AuthService.Domain.Constants;

namespace ParkEase.AuthService.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = Roles.Admin)]
[Produces("application/json")]
public class AdminController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly ILogger<AdminController> _logger;

    public AdminController(IUserService userService, ILogger<AdminController> logger)
    {
        _userService = userService;
        _logger = logger;
    }

    /// <summary>Retrieves all registered users. Admin only.</summary>
    [HttpGet("users")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<AdminUserResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAllUsers()
    {
        var users = await _userService.GetAllUsersAsync();
        return Ok(ApiResponse<IEnumerable<AdminUserResponse>>.Ok(users));
    }

    /// <summary>Retrieves a specific user by ID. Admin only.</summary>
    [HttpGet("users/{id}")]
    [ProducesResponseType(typeof(ApiResponse<AdminUserResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetUserById([FromRoute] string id)
    {
        var user = await _userService.GetUserByIdAsync(id);
        return Ok(ApiResponse<AdminUserResponse>.Ok(user));
    }

    /// <summary>Activates or deactivates a user account. Admin only.</summary>
    [HttpPatch("users/{id}/status")]
    [ProducesResponseType(typeof(ApiResponse<AdminUserResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> UpdateUserStatus([FromRoute] string id, [FromBody] UpdateUserStatusRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.Fail("Validation failed.", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));

        var user = await _userService.UpdateUserStatusAsync(id, request);
        var statusText = user.IsActive ? "activated" : "deactivated";
        return Ok(ApiResponse<AdminUserResponse>.Ok(user, $"User account {statusText} successfully."));
    }
}
