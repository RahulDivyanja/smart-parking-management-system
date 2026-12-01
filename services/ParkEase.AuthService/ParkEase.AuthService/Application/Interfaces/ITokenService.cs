using ParkEase.AuthService.Domain.Entities;

namespace ParkEase.AuthService.Application.Interfaces;

public interface ITokenService
{
    /// <summary>Generates a signed JWT access token for the given user and their roles.</summary>
    Task<(string Token, int ExpiresInSeconds)> GenerateAccessTokenAsync(ApplicationUser user);

    /// <summary>Generates a cryptographically random refresh token string.</summary>
    string GenerateRefreshToken();
}
