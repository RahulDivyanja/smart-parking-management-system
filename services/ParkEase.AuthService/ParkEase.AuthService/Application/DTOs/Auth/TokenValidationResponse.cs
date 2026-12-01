namespace ParkEase.AuthService.Application.DTOs.Auth;

public class TokenValidationResponse
{
    public bool IsValid { get; init; }
    public string UserId { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
}
