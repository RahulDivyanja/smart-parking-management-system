using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ParkEase.AuthService.Application.DTOs.Users;
using ParkEase.AuthService.Application.Interfaces;
using ParkEase.AuthService.Domain.Entities;

namespace ParkEase.AuthService.Application.Services;

public class UserService : IUserService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<UserService> _logger;

    public UserService(UserManager<ApplicationUser> userManager, ILogger<UserService> logger)
    {
        _userManager = userManager;
        _logger = logger;
    }

    public async Task<UserProfileResponse> GetProfileAsync(string userId)
    {
        var user = await FindUserByIdOrThrowAsync(userId);
        var roles = await _userManager.GetRolesAsync(user);
        return MapToProfileResponse(user, roles.FirstOrDefault() ?? string.Empty);
    }

    public async Task<UserProfileResponse> UpdateProfileAsync(string userId, UpdateProfileRequest request)
    {
        var user = await FindUserByIdOrThrowAsync(userId);

        user.FirstName = request.FirstName;
        user.LastName = request.LastName;
        user.PhoneNumber = request.PhoneNumber;
        user.UpdatedAt = DateTime.UtcNow;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(e => e.Description);
            throw new InvalidOperationException(string.Join("; ", errors));
        }

        _logger.LogInformation("Profile updated for user {UserId}.", userId);
        var roles = await _userManager.GetRolesAsync(user);
        return MapToProfileResponse(user, roles.FirstOrDefault() ?? string.Empty);
    }

    public async Task ChangePasswordAsync(string userId, ChangePasswordRequest request)
    {
        var user = await FindUserByIdOrThrowAsync(userId);

        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(e => e.Description);
            throw new InvalidOperationException(string.Join("; ", errors));
        }

        user.UpdatedAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        _logger.LogInformation("Password changed for user {UserId}.", userId);
    }

    public async Task<IEnumerable<AdminUserResponse>> GetAllUsersAsync()
    {
        var users = await _userManager.Users.OrderBy(u => u.CreatedAt).ToListAsync();
        var responses = new List<AdminUserResponse>(users.Count);
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            responses.Add(MapToAdminResponse(user, roles));
        }
        return responses;
    }

    public async Task<AdminUserResponse> GetUserByIdAsync(string userId)
    {
        var user = await FindUserByIdOrThrowAsync(userId);
        var roles = await _userManager.GetRolesAsync(user);
        return MapToAdminResponse(user, roles);
    }

    public async Task<AdminUserResponse> UpdateUserStatusAsync(string userId, UpdateUserStatusRequest request)
    {
        var user = await FindUserByIdOrThrowAsync(userId);

        user.IsActive = request.IsActive;
        user.UpdatedAt = DateTime.UtcNow;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(e => e.Description);
            throw new InvalidOperationException(string.Join("; ", errors));
        }

        _logger.LogInformation("User {UserId} status set to IsActive={IsActive}.", userId, request.IsActive);
        var roles = await _userManager.GetRolesAsync(user);
        return MapToAdminResponse(user, roles);
    }

    private async Task<ApplicationUser> FindUserByIdOrThrowAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            throw new KeyNotFoundException($"User with ID '{userId}' was not found.");
        return user;
    }

    private static UserProfileResponse MapToProfileResponse(ApplicationUser user, string role) => new()
    {
        Id = user.Id,
        Email = user.Email ?? string.Empty,
        FirstName = user.FirstName,
        LastName = user.LastName,
        PhoneNumber = user.PhoneNumber,
        Role = role,
        IsActive = user.IsActive,
        CreatedAt = user.CreatedAt,
        UpdatedAt = user.UpdatedAt
    };

    private static AdminUserResponse MapToAdminResponse(ApplicationUser user, IList<string> roles) => new()
    {
        Id = user.Id,
        Email = user.Email ?? string.Empty,
        FirstName = user.FirstName,
        LastName = user.LastName,
        PhoneNumber = user.PhoneNumber,
        Roles = roles,
        IsActive = user.IsActive,
        CreatedAt = user.CreatedAt,
        UpdatedAt = user.UpdatedAt
    };
}
