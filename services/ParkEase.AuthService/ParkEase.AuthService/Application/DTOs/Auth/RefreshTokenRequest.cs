using System.ComponentModel.DataAnnotations;

namespace ParkEase.AuthService.Application.DTOs.Auth;

public class RefreshTokenRequest
{
    [Required]
    public string RefreshToken { get; set; } = string.Empty;
}
