using ParkEase.AuthService.Application.DTOs.Auth;

namespace ParkEase.AuthService.Application.Interfaces;

public interface IAuthService
{
    Task<AuthResponse> RegisterDriverAsync(RegisterDriverRequest request);
    Task<AuthResponse> RegisterOwnerAsync(RegisterOwnerRequest request);
    Task<AuthResponse> LoginAsync(LoginRequest request);
    Task<AuthResponse> RefreshTokenAsync(RefreshTokenRequest request);
    Task LogoutAsync(string userId, LogoutRequest? request = null);
    Task<string?> ForgotPasswordAsync(ForgotPasswordRequest request);
    Task ResetPasswordAsync(ResetPasswordRequest request);
}
