namespace ParkEase.AuthService.Application.DTOs.Auth;

public class LogoutRequest
{
    /// <summary>Optional specific refresh token to revoke. If omitted, all active refresh tokens for the user are revoked.</summary>
    public string? RefreshToken { get; set; }
}
