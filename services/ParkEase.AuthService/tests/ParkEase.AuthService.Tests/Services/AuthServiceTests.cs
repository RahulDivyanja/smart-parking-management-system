using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Moq;
using ParkEase.AuthService.Application.DTOs.Auth;
using ParkEase.AuthService.Application.Interfaces;
using ParkEase.AuthService.Application.Services;
using ParkEase.AuthService.Domain.Constants;
using ParkEase.AuthService.Domain.Entities;
using ParkEase.AuthService.Infrastructure.Data;
using ParkEase.AuthService.Tests.Helpers;
using Xunit;

namespace ParkEase.AuthService.Tests.Services;

public class AuthServiceTests
{
    private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;
    private readonly Mock<ITokenService> _tokenServiceMock;
    private readonly ApplicationDbContext _dbContext;
    private readonly IConfiguration _configuration;
    private readonly Mock<IHostEnvironment> _environmentMock;
    private readonly Mock<ILogger<AuthService>> _loggerMock;
    private readonly AuthService _authService;

    public AuthServiceTests()
    {
        _userManagerMock = MockUserManagerFactory.Create();
        _tokenServiceMock = new Mock<ITokenService>();
        _tokenServiceMock.Setup(t => t.GenerateRefreshToken()).Returns("mock-refresh-token");

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        _dbContext = new ApplicationDbContext(options);

        _configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JwtSettings:RefreshTokenExpirationDays"] = "7"
            })
            .Build();

        _environmentMock = new Mock<IHostEnvironment>();
        _environmentMock.Setup(e => e.EnvironmentName).Returns(Environments.Development);

        _loggerMock = new Mock<ILogger<AuthService>>();
        _authService = new AuthService(
            _userManagerMock.Object,
            _tokenServiceMock.Object,
            _dbContext,
            _configuration,
            _environmentMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task RegisterDriverAsync_WithValidRequest_ReturnsAuthResponse()
    {
        // Arrange
        var request = new RegisterDriverRequest
        {
            Email = "driver@test.com",
            Password = "Test@1234",
            ConfirmPassword = "Test@1234",
            FirstName = "John",
            LastName = "Driver"
        };

        _userManagerMock.Setup(m => m.FindByEmailAsync(request.Email))
            .ReturnsAsync((ApplicationUser?)null);

        _userManagerMock.Setup(m => m.CreateAsync(It.IsAny<ApplicationUser>(), request.Password))
            .ReturnsAsync(IdentityResult.Success);

        _userManagerMock.Setup(m => m.AddToRoleAsync(It.IsAny<ApplicationUser>(), Roles.Driver))
            .ReturnsAsync(IdentityResult.Success);

        _tokenServiceMock.Setup(t => t.GenerateAccessTokenAsync(It.IsAny<ApplicationUser>()))
            .ReturnsAsync(("mock-jwt-token", 3600));

        // Act
        var result = await _authService.RegisterDriverAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("mock-jwt-token", result.AccessToken);
        Assert.Equal("Bearer", result.TokenType);
        Assert.Equal(3600, result.ExpiresIn);
        Assert.Equal(request.Email, result.User.Email);
        Assert.Equal(Roles.Driver, result.User.Role);
    }

    [Fact]
    public async Task RegisterDriverAsync_WithExistingEmail_ThrowsInvalidOperationException()
    {
        // Arrange
        var request = new RegisterDriverRequest
        {
            Email = "existing@test.com",
            Password = "Test@1234",
            ConfirmPassword = "Test@1234",
            FirstName = "John",
            LastName = "Doe"
        };

        _userManagerMock.Setup(m => m.FindByEmailAsync(request.Email))
            .ReturnsAsync(new ApplicationUser { Email = request.Email });

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _authService.RegisterDriverAsync(request));
    }

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ReturnsAuthResponse()
    {
        // Arrange
        var request = new LoginRequest { Email = "driver@test.com", Password = "Test@1234" };
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            Email = request.Email,
            IsActive = true
        };

        _userManagerMock.Setup(m => m.FindByEmailAsync(request.Email))
            .ReturnsAsync(user);

        _userManagerMock.Setup(m => m.CheckPasswordAsync(user, request.Password))
            .ReturnsAsync(true);

        _userManagerMock.Setup(m => m.GetRolesAsync(user))
            .ReturnsAsync(new List<string> { Roles.Driver });

        _tokenServiceMock.Setup(t => t.GenerateAccessTokenAsync(user))
            .ReturnsAsync(("mock-jwt-token", 3600));

        // Act
        var result = await _authService.LoginAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("mock-jwt-token", result.AccessToken);
        Assert.Equal(request.Email, result.User.Email);
    }

    [Fact]
    public async Task LoginAsync_WithInvalidPassword_ThrowsUnauthorizedException()
    {
        // Arrange
        var request = new LoginRequest { Email = "driver@test.com", Password = "WrongPassword" };
        var user = new ApplicationUser { Email = request.Email, IsActive = true };

        _userManagerMock.Setup(m => m.FindByEmailAsync(request.Email))
            .ReturnsAsync(user);

        _userManagerMock.Setup(m => m.CheckPasswordAsync(user, request.Password))
            .ReturnsAsync(false);

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _authService.LoginAsync(request));
    }

    [Fact]
    public async Task LoginAsync_WithInactiveAccount_ThrowsUnauthorizedException()
    {
        // Arrange
        var request = new LoginRequest { Email = "inactive@test.com", Password = "Test@1234" };
        var user = new ApplicationUser { Email = request.Email, IsActive = false };

        _userManagerMock.Setup(m => m.FindByEmailAsync(request.Email))
            .ReturnsAsync(user);

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _authService.LoginAsync(request));
    }

    [Fact]
    public async Task LoginAsync_WithNonExistentEmail_ThrowsUnauthorizedException()
    {
        // Arrange
        var request = new LoginRequest { Email = "ghost@test.com", Password = "Test@1234" };

        _userManagerMock.Setup(m => m.FindByEmailAsync(request.Email))
            .ReturnsAsync((ApplicationUser?)null);

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _authService.LoginAsync(request));
    }

    [Fact]
    public async Task RegisterOwnerAsync_WithValidRequest_ReturnsAuthResponseWithOwnerRole()
    {
        // Arrange
        var request = new RegisterOwnerRequest
        {
            Email = "owner@test.com",
            Password = "Test@1234",
            ConfirmPassword = "Test@1234",
            FirstName = "Jane",
            LastName = "Owner"
        };

        _userManagerMock.Setup(m => m.FindByEmailAsync(request.Email))
            .ReturnsAsync((ApplicationUser?)null);

        _userManagerMock.Setup(m => m.CreateAsync(It.IsAny<ApplicationUser>(), request.Password))
            .ReturnsAsync(IdentityResult.Success);

        _userManagerMock.Setup(m => m.AddToRoleAsync(It.IsAny<ApplicationUser>(), Roles.ParkingOwner))
            .ReturnsAsync(IdentityResult.Success);

        _tokenServiceMock.Setup(t => t.GenerateAccessTokenAsync(It.IsAny<ApplicationUser>()))
            .ReturnsAsync(("mock-jwt-token", 3600));

        // Act
        var result = await _authService.RegisterOwnerAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(Roles.ParkingOwner, result.User.Role);
    }
}
