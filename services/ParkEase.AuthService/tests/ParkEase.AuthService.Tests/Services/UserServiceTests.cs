using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Moq;
using ParkEase.AuthService.Application.DTOs.Users;
using ParkEase.AuthService.Application.Services;
using ParkEase.AuthService.Domain.Entities;
using ParkEase.AuthService.Tests.Helpers;
using Xunit;

namespace ParkEase.AuthService.Tests.Services;

public class UserServiceTests
{
    private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;
    private readonly Mock<ILogger<UserService>> _loggerMock;
    private readonly UserService _userService;

    public UserServiceTests()
    {
        _userManagerMock = MockUserManagerFactory.Create();
        _loggerMock = new Mock<ILogger<UserService>>();
        _userService = new UserService(_userManagerMock.Object, _loggerMock.Object);
    }

    [Fact]
    public async Task GetProfileAsync_WithValidUserId_ReturnsProfile()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var user = new ApplicationUser
        {
            Id = userId,
            Email = "user@test.com",
            FirstName = "John",
            LastName = "Doe",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _userManagerMock.Setup(m => m.FindByIdAsync(userId))
            .ReturnsAsync(user);

        _userManagerMock.Setup(m => m.GetRolesAsync(user))
            .ReturnsAsync(new List<string> { "Driver" });

        // Act
        var result = await _userService.GetProfileAsync(userId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(userId, result.Id);
        Assert.Equal("user@test.com", result.Email);
        Assert.Equal("Driver", result.Role);
    }

    [Fact]
    public async Task GetProfileAsync_WithInvalidUserId_ThrowsKeyNotFoundException()
    {
        // Arrange
        var userId = "nonexistent-id";
        _userManagerMock.Setup(m => m.FindByIdAsync(userId))
            .ReturnsAsync((ApplicationUser?)null);

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => _userService.GetProfileAsync(userId));
    }

    [Fact]
    public async Task UpdateProfileAsync_WithValidRequest_ReturnsUpdatedProfile()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var user = new ApplicationUser
        {
            Id = userId,
            Email = "user@test.com",
            FirstName = "OldFirst",
            LastName = "OldLast",
            IsActive = true
        };

        var request = new UpdateProfileRequest
        {
            FirstName = "NewFirst",
            LastName = "NewLast",
            PhoneNumber = "+1234567890"
        };

        _userManagerMock.Setup(m => m.FindByIdAsync(userId))
            .ReturnsAsync(user);

        _userManagerMock.Setup(m => m.UpdateAsync(It.IsAny<ApplicationUser>()))
            .ReturnsAsync(IdentityResult.Success);

        _userManagerMock.Setup(m => m.GetRolesAsync(It.IsAny<ApplicationUser>()))
            .ReturnsAsync(new List<string> { "Driver" });

        // Act
        var result = await _userService.UpdateProfileAsync(userId, request);

        // Assert
        Assert.Equal("NewFirst", result.FirstName);
        Assert.Equal("NewLast", result.LastName);
        Assert.Equal("+1234567890", result.PhoneNumber);
    }

    [Fact]
    public async Task ChangePasswordAsync_WithValidRequest_CompletesSuccessfully()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var user = new ApplicationUser { Id = userId, Email = "user@test.com" };
        var request = new ChangePasswordRequest
        {
            CurrentPassword = "OldPassword@1",
            NewPassword = "NewPassword@1",
            ConfirmNewPassword = "NewPassword@1"
        };

        _userManagerMock.Setup(m => m.FindByIdAsync(userId))
            .ReturnsAsync(user);

        _userManagerMock.Setup(m => m.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword))
            .ReturnsAsync(IdentityResult.Success);

        _userManagerMock.Setup(m => m.UpdateAsync(It.IsAny<ApplicationUser>()))
            .ReturnsAsync(IdentityResult.Success);

        // Act & Assert — should not throw
        await _userService.ChangePasswordAsync(userId, request);
    }

    [Fact]
    public async Task UpdateUserStatusAsync_DeactivatesUser()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var user = new ApplicationUser { Id = userId, Email = "user@test.com", IsActive = true };
        var request = new UpdateUserStatusRequest { IsActive = false };

        _userManagerMock.Setup(m => m.FindByIdAsync(userId))
            .ReturnsAsync(user);

        _userManagerMock.Setup(m => m.UpdateAsync(It.IsAny<ApplicationUser>()))
            .ReturnsAsync(IdentityResult.Success);

        _userManagerMock.Setup(m => m.GetRolesAsync(It.IsAny<ApplicationUser>()))
            .ReturnsAsync(new List<string> { "Driver" });

        // Act
        var result = await _userService.UpdateUserStatusAsync(userId, request);

        // Assert
        Assert.False(result.IsActive);
    }
}
