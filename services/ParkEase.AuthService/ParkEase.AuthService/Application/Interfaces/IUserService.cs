using ParkEase.AuthService.Application.DTOs.Users;

namespace ParkEase.AuthService.Application.Interfaces;

public interface IUserService
{
    Task<UserProfileResponse> GetProfileAsync(string userId);
    Task<UserProfileResponse> UpdateProfileAsync(string userId, UpdateProfileRequest request);
    Task ChangePasswordAsync(string userId, ChangePasswordRequest request);
    Task<IEnumerable<AdminUserResponse>> GetAllUsersAsync();
    Task<AdminUserResponse> GetUserByIdAsync(string userId);
    Task<AdminUserResponse> UpdateUserStatusAsync(string userId, UpdateUserStatusRequest request);
}
