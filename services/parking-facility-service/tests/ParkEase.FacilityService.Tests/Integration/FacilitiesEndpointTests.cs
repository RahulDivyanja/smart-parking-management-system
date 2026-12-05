using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using ParkEase.FacilityService.Application.DTOs.Common;
using ParkEase.FacilityService.Application.DTOs.Facilities;
using ParkEase.FacilityService.Domain.Constants;
using ParkEase.FacilityService.Infrastructure.Data;
using Xunit;

namespace ParkEase.FacilityService.Tests.Integration;

public class FacilitiesEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string TestSecret = "Test_Only_ParkEase_Jwt_Secret_Key_32Chars!";
    private readonly WebApplicationFactory<Program> _factory;

    public FacilitiesEndpointTests(WebApplicationFactory<Program> factory)
    {
        var dbName = $"FacilityIntegrationDb_{Guid.NewGuid()}";
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("JwtSettings:Issuer", "ParkEase.AuthService");
            builder.UseSetting("JwtSettings:Audience", "ParkEase.Clients");
            builder.UseSetting("JwtSettings:SecretKey", TestSecret);
            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<FacilityDbContext>));
                if (descriptor != null)
                    services.Remove(descriptor);

                services.AddDbContext<FacilityDbContext>(options => options.UseInMemoryDatabase(dbName));
            });
        });
    }

    [Fact]
    public async Task OwnerCreatesFacility_AdminApproves_PublicAndBookingCanFetchIt()
    {
        var client = _factory.CreateClient();
        var ownerToken = GenerateToken("owner-123", Roles.ParkingOwner);
        var adminToken = GenerateToken("admin-123", Roles.Admin);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ownerToken);
        var createRes = await client.PostAsJsonAsync("/api/v1/facilities", new CreateFacilityRequest
        {
            Name = "Airport Express Parking",
            Description = "24/7 shuttle parking",
            Address = "100 Airport Blvd",
            City = "Katunayake",
            Latitude = 7.1808m,
            Longitude = 79.8841m,
            ContactPhone = "+94112255555",
            ContactEmail = "airport@parkease.com",
            TotalCapacity = 100,
            HourlyRate = 6.00m,
            Currency = "USD"
        });
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);

        var createdEnvelope = await createRes.Content.ReadFromJsonAsync<ApiResponse<FacilityResponse>>();
        Assert.NotNull(createdEnvelope?.Data);
        var facilityId = createdEnvelope!.Data!.Id;

        // Public cannot fetch pending facility yet
        client.DefaultRequestHeaders.Authorization = null;
        var publicPendingRes = await client.GetAsync($"/api/v1/facilities/{facilityId}");
        Assert.Equal(HttpStatusCode.NotFound, publicPendingRes.StatusCode);

        // Admin approves
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var approveRes = await client.PutAsync($"/api/v1/admin/facilities/{facilityId}/approve", null);
        Assert.Equal(HttpStatusCode.OK, approveRes.StatusCode);

        // Public & booking-service can now fetch it
        client.DefaultRequestHeaders.Authorization = null;
        var publicApprovedRes = await client.GetAsync($"/api/v1/facilities/{facilityId}");
        Assert.Equal(HttpStatusCode.OK, publicApprovedRes.StatusCode);
        var fetched = await publicApprovedRes.Content.ReadFromJsonAsync<ApiResponse<FacilityResponse>>();
        Assert.Equal(100, fetched?.Data?.TotalCapacity);
        Assert.Equal(6.00m, fetched?.Data?.HourlyRate);
    }

    [Fact]
    public async Task DriverCannotCreateFacility_ReturnsForbidden()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", GenerateToken("driver-1", Roles.Driver));

        var res = await client.PostAsJsonAsync("/api/v1/facilities", new CreateFacilityRequest
        {
            Name = "Unauthorized",
            Address = "Addr",
            City = "City",
            ContactPhone = "1234567",
            ContactEmail = "x@y.com",
            TotalCapacity = 10,
            HourlyRate = 2m
        });

        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    private static string GenerateToken(string userId, string role)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestSecret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: "ParkEase.AuthService",
            audience: "ParkEase.Clients",
            claims: new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, userId),
                new Claim(ClaimTypes.NameIdentifier, userId),
                new Claim(ClaimTypes.Role, role)
            },
            expires: DateTime.UtcNow.AddMinutes(30),
            signingCredentials: creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
