using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ParkEase.AuthService.Application.DTOs.Auth;
using ParkEase.AuthService.Application.Interfaces;
using ParkEase.AuthService.Domain.Constants;
using ParkEase.AuthService.Domain.Entities;
using ParkEase.AuthService.Infrastructure.Data;

namespace ParkEase.AuthService.Application.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITokenService _tokenService;
    private readonly ApplicationDbContext _dbContext;
    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        ITokenService tokenService,
        ApplicationDbContext dbContext,
        IConfiguration configuration,
        IHostEnvironment environment,
        ILogger<AuthService> logger)
    {
        _userManager = userManager;
        _tokenService = tokenService;
        _dbContext = dbContext;
        _configuration = configuration;
        _environment = environment;
        _logger = logger;
    }

    public async Task<AuthResponse> RegisterDriverAsync(RegisterDriverRequest request)
    {
        return await RegisterUserAsync(request.Email, request.Password, request.FirstName, request.LastName, Roles.Driver);
    }

    public async Task<AuthResponse> RegisterOwnerAsync(RegisterOwnerRequest request)
    {
        return await RegisterUserAsync(request.Email, request.Password, request.FirstName, request.LastName, Roles.ParkingOwner);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null || !user.IsActive)
        {
            _logger.LogWarning("Login failed for email {Email}: user not found or inactive.", request.Email);
            throw new UnauthorizedAccessException("Invalid credentials or account is inactive.");
        }

        var passwordValid = await _userManager.CheckPasswordAsync(user, request.Password);
        if (!passwordValid)
        {
            _logger.LogWarning("Login failed for email {Email}: incorrect password.", request.Email);
            throw new UnauthorizedAccessException("Invalid credentials or account is inactive.");
        }

        _logger.LogInformation("User {UserId} logged in successfully.", user.Id);
        return await IssueTokensAndBuildResponseAsync(user);
    }

    public async Task<AuthResponse> RefreshTokenAsync(RefreshTokenRequest request)
    {
        var existingToken = await _dbContext.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.Token == request.RefreshToken);

        if (existingToken is null || !existingToken.IsActive || !existingToken.User.IsActive)
        {
            _logger.LogWarning("Refresh token rejected: invalid, expired, revoked, or inactive user.");
            throw new UnauthorizedAccessException("Invalid or expired refresh token.");
        }

        // Rotate: revoke the used refresh token before issuing a new pair
        existingToken.RevokedAt = DateTime.UtcNow;

        _logger.LogInformation("Refresh token rotated for user {UserId}.", existingToken.UserId);
        return await IssueTokensAndBuildResponseAsync(existingToken.User);
    }

    public async Task LogoutAsync(string userId, LogoutRequest? request = null)
    {
        var query = _dbContext.RefreshTokens
            .Where(rt => rt.UserId == userId && rt.RevokedAt == null);

        if (!string.IsNullOrWhiteSpace(request?.RefreshToken))
        {
            query = query.Where(rt => rt.Token == request.RefreshToken);
        }

        var tokensToRevoke = await query.ToListAsync();
        if (tokensToRevoke.Count > 0)
        {
            var now = DateTime.UtcNow;
            foreach (var token in tokensToRevoke)
            {
                token.RevokedAt = now;
            }

            await _dbContext.SaveChangesAsync();
        }

        _logger.LogInformation("User {UserId} logged out ({Count} refresh token(s) revoked).", userId, tokensToRevoke.Count);
    }

    public async Task<string?> ForgotPasswordAsync(ForgotPasswordRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null || !user.IsActive)
        {
            // Do not reveal whether the account exists
            _logger.LogInformation("Password reset requested for non-existent or inactive email.");
            return null;
        }

        var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
        _logger.LogInformation("Password reset token generated for user {UserId}.", user.Id);

        // Only return the token in Development so local testing works without an email/notification service
        return _environment.IsDevelopment() ? resetToken : null;
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null || !user.IsActive)
        {
            throw new InvalidOperationException("Invalid password reset request.");
        }

        var result = await _userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(e => e.Description);
            throw new InvalidOperationException(string.Join("; ", errors));
        }

        user.UpdatedAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        // Revoke all active refresh tokens after a password reset
        await LogoutAsync(user.Id);

        _logger.LogInformation("Password reset completed for user {UserId}.", user.Id);
    }

    private async Task<AuthResponse> RegisterUserAsync(string email, string password, string firstName, string lastName, string role)
    {
        var existingUser = await _userManager.FindByEmailAsync(email);
        if (existingUser is not null)
        {
            _logger.LogWarning("Registration failed: email {Email} is already in use.", email);
            throw new InvalidOperationException($"An account with email '{email}' already exists.");
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = firstName,
            LastName = lastName,
            IsActive = true,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            var errors = createResult.Errors.Select(e => e.Description);
            _logger.LogWarning("Registration failed for {Email}: {Errors}", email, string.Join(", ", errors));
            throw new InvalidOperationException(string.Join("; ", errors));
        }

        var roleResult = await _userManager.AddToRoleAsync(user, role);
        if (!roleResult.Succeeded)
        {
            // If role assignment fails, clean up the created user
            await _userManager.DeleteAsync(user);
            var errors = roleResult.Errors.Select(e => e.Description);
            throw new InvalidOperationException($"Failed to assign role: {string.Join("; ", errors)}");
        }

        _logger.LogInformation("User {UserId} registered as {Role}.", user.Id, role);
        return await IssueTokensAndBuildResponseAsync(user, role);
    }

    private async Task<AuthResponse> IssueTokensAndBuildResponseAsync(ApplicationUser user, string? knownRole = null)
    {
        var (accessToken, expiresIn) = await _tokenService.GenerateAccessTokenAsync(user);
        var refreshTokenValue = _tokenService.GenerateRefreshToken();

        if (!int.TryParse(_configuration["JwtSettings:RefreshTokenExpirationDays"], out var refreshDays))
            refreshDays = 7;

        var refreshToken = new RefreshToken
        {
            Token = refreshTokenValue,
            UserId = user.Id,
            ExpiresAt = DateTime.UtcNow.AddDays(refreshDays),
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.RefreshTokens.Add(refreshToken);
        await _dbContext.SaveChangesAsync();

        var role = knownRole ?? (await _userManager.GetRolesAsync(user)).FirstOrDefault() ?? string.Empty;

        return new AuthResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshTokenValue,
            ExpiresIn = expiresIn,
            User = new UserInfo
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Role = role
            }
        };
    }
}
