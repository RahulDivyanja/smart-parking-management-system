using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using ParkEase.FacilityService.Application.DTOs.Availability;
using ParkEase.FacilityService.Application.Services;
using ParkEase.FacilityService.Domain.Entities;
using ParkEase.FacilityService.Infrastructure.Data;
using Xunit;

namespace ParkEase.FacilityService.Tests.Services;

public class AvailabilityServiceTests
{
    private static async Task<(FacilityDbContext db, Guid facilityId)> SeedFacilityAsync(int capacity = 10, int available = 5)
    {
        var options = new DbContextOptionsBuilder<FacilityDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new FacilityDbContext(options);

        var facility = new ParkingFacility
        {
            OwnerId = "owner-1",
            Name = "Test Garage",
            Address = "1 Main St",
            City = "Colombo",
            ContactPhone = "123",
            ContactEmail = "test@parkease.com",
            Availability = new ParkingAvailability
            {
                TotalCapacity = capacity,
                AvailableSpaces = available
            }
        };

        db.ParkingFacilities.Add(facility);
        await db.SaveChangesAsync();
        return (db, facility.Id);
    }

    [Fact]
    public async Task UpdateAvailability_WithDelta_ShouldIncrementAndDecrementWithinBounds()
    {
        var (db, facilityId) = await SeedFacilityAsync(capacity: 10, available: 5);
        await using var _ = db;
        var sut = new AvailabilityService(db, NullLogger<AvailabilityService>.Instance);

        var afterEntry = await sut.UpdateAvailabilityAsync(facilityId, "owner-1", new UpdateAvailabilityRequest { Delta = -1 });
        Assert.Equal(4, afterEntry.AvailableSpaces);
        Assert.Equal(6, afterEntry.OccupiedSpaces);

        var afterExit = await sut.UpdateAvailabilityAsync(facilityId, "owner-1", new UpdateAvailabilityRequest { Delta = 2 });
        Assert.Equal(6, afterExit.AvailableSpaces);
    }

    [Fact]
    public async Task UpdateAvailability_ExceedingCapacityOrNegative_ShouldThrow()
    {
        var (db, facilityId) = await SeedFacilityAsync(capacity: 10, available: 9);
        await using var _ = db;
        var sut = new AvailabilityService(db, NullLogger<AvailabilityService>.Instance);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sut.UpdateAvailabilityAsync(facilityId, "owner-1", new UpdateAvailabilityRequest { Delta = 5 }));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sut.UpdateAvailabilityAsync(facilityId, "owner-1", new UpdateAvailabilityRequest { Delta = -20 }));
    }

    [Fact]
    public async Task UpdateAvailability_ByNonOwner_ShouldThrowUnauthorizedAccessException()
    {
        var (db, facilityId) = await SeedFacilityAsync();
        await using var _ = db;
        var sut = new AvailabilityService(db, NullLogger<AvailabilityService>.Instance);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            sut.UpdateAvailabilityAsync(facilityId, "other-owner", new UpdateAvailabilityRequest { AvailableSpaces = 3 }));
    }
}
