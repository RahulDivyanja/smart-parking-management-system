using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using ParkEase.FacilityService.Application.DTOs.Facilities;
using ParkEase.FacilityService.Application.DTOs.OperatingHours;
using ParkEase.FacilityService.Application.DTOs.Rates;
using ParkEase.FacilityService.Domain.Enums;
using ParkEase.FacilityService.Infrastructure.Data;
using Xunit;
using FacilityAppService = ParkEase.FacilityService.Application.Services.FacilityService;

namespace ParkEase.FacilityService.Tests.Services;

public class FacilityServiceTests
{
    private static FacilityDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<FacilityDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new FacilityDbContext(options);
    }

    private static CreateFacilityRequest SampleCreateRequest(string city = "Colombo", decimal rate = 5.00m, int capacity = 50) => new()
    {
        Name = "Central Park Garage",
        Description = "Covered multi-level parking",
        Address = "123 Galle Road",
        City = city,
        Latitude = 6.9271m,
        Longitude = 79.8612m,
        ContactPhone = "+94112345678",
        ContactEmail = "garage@parkease.com",
        TotalCapacity = capacity,
        HourlyRate = rate,
        Currency = "USD",
        DailyMaxRate = 30.00m,
        OperatingHours = new List<OperatingHourDto>
        {
            new() { DayOfWeek = DayOfWeek.Monday, OpenTime = TimeSpan.FromHours(6), CloseTime = TimeSpan.FromHours(22), IsClosed = false }
        }
    };

    [Fact]
    public async Task CreateFacility_ShouldSetPendingStatusAndInitialAvailability()
    {
        await using var db = CreateDbContext();
        var sut = new FacilityAppService(db, NullLogger<FacilityAppService>.Instance);

        var result = await sut.CreateFacilityAsync("owner-1", SampleCreateRequest());

        Assert.Equal(ApprovalStatus.Pending.ToString(), result.ApprovalStatus);
        Assert.True(result.IsActive);
        Assert.Equal(50, result.TotalCapacity);
        Assert.Equal(50, result.AvailableSpaces);
        Assert.Equal(5.00m, result.HourlyRate);
    }

    [Fact]
    public async Task GetFacilityById_WhenPending_ShouldHideFromPublicAndShowToOwnerAndAdmin()
    {
        await using var db = CreateDbContext();
        var sut = new FacilityAppService(db, NullLogger<FacilityAppService>.Instance);
        var created = await sut.CreateFacilityAsync("owner-1", SampleCreateRequest());

        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.GetFacilityByIdAsync(created.Id, null, isAdmin: false));
        var ownerView = await sut.GetFacilityByIdAsync(created.Id, "owner-1", isAdmin: false);
        var adminView = await sut.GetFacilityByIdAsync(created.Id, "admin-1", isAdmin: true);

        Assert.Equal(created.Id, ownerView.Id);
        Assert.Equal(created.Id, adminView.Id);
    }

    [Fact]
    public async Task SearchFacilities_ShouldReturnOnlyApprovedAndActiveFacilitiesWithGeoAndRateFilter()
    {
        await using var db = CreateDbContext();
        var sut = new FacilityAppService(db, NullLogger<FacilityAppService>.Instance);

        var approved = await sut.CreateFacilityAsync("owner-1", SampleCreateRequest("Colombo", 4.50m, 40));
        await sut.ApproveFacilityAsync(approved.Id, "admin-1");

        var pending = await sut.CreateFacilityAsync("owner-1", SampleCreateRequest("Colombo", 3.00m, 20));
        var rejected = await sut.CreateFacilityAsync("owner-1", SampleCreateRequest("Colombo", 2.00m, 20));
        await sut.RejectFacilityAsync(rejected.Id, "admin-1", new RejectFacilityRequest { Reason = "Incomplete docs" });

        var search = await sut.SearchFacilitiesAsync(new FacilitySearchQuery
        {
            City = "Colombo",
            Latitude = 6.9271m,
            Longitude = 79.8612m,
            RadiusKm = 5,
            MaxRate = 5.00m
        });

        Assert.Single(search.Items);
        Assert.Equal(approved.Id, search.Items[0].Id);
        Assert.NotNull(search.Items[0].DistanceKm);
        Assert.DoesNotContain(search.Items, x => x.Id == pending.Id || x.Id == rejected.Id);
    }

    [Fact]
    public async Task UpdateFacility_ByNonOwner_ShouldThrowUnauthorizedAccessException()
    {
        await using var db = CreateDbContext();
        var sut = new FacilityAppService(db, NullLogger<FacilityAppService>.Instance);
        var created = await sut.CreateFacilityAsync("owner-1", SampleCreateRequest());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            sut.UpdateFacilityAsync(created.Id, "owner-2", new UpdateFacilityRequest
            {
                Name = "Hack",
                Address = "Addr",
                City = "City",
                ContactPhone = "123",
                ContactEmail = "a@b.com"
            }));
    }

    [Fact]
    public async Task UpdateRates_ShouldDeactivateOldRateAndActivateNewRate()
    {
        await using var db = CreateDbContext();
        var sut = new FacilityAppService(db, NullLogger<FacilityAppService>.Instance);
        var created = await sut.CreateFacilityAsync("owner-1", SampleCreateRequest());

        var updatedRate = await sut.UpdateRatesAsync(created.Id, "owner-1", new UpdateRateRequest
        {
            HourlyRate = 7.50m,
            Currency = "USD",
            DailyMaxRate = 40.00m
        });

        Assert.Equal(7.50m, updatedRate.HourlyRate);
        var activeRates = await db.ParkingRates.Where(r => r.FacilityId == created.Id && r.IsActive).ToListAsync();
        Assert.Single(activeRates);
        Assert.Equal(7.50m, activeRates[0].HourlyRate);
    }
}
