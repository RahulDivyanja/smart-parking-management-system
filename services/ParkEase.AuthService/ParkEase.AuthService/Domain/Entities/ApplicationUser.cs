using Microsoft.AspNetCore.Identity;

namespace ParkEase.AuthService.Domain.Entities;

/// <summary>
/// Extends ASP.NET Core IdentityUser with ParkEase-specific profile fields.
/// Password hashing is handled entirely by ASP.NET Core Identity — never store plain-text passwords.
/// </summary>
public class ApplicationUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}
