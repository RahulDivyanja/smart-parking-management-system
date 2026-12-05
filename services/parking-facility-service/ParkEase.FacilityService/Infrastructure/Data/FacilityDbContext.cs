using Microsoft.EntityFrameworkCore;
using ParkEase.FacilityService.Domain.Entities;

namespace ParkEase.FacilityService.Infrastructure.Data;

public class FacilityDbContext : DbContext
{
    public FacilityDbContext(DbContextOptions<FacilityDbContext> options) : base(options)
    {
    }

    public DbSet<ParkingFacility> ParkingFacilities => Set<ParkingFacility>();
    public DbSet<ParkingAvailability> ParkingAvailabilities => Set<ParkingAvailability>();
    public DbSet<ParkingRate> ParkingRates => Set<ParkingRate>();
    public DbSet<FacilityOperatingHour> FacilityOperatingHours => Set<FacilityOperatingHour>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FacilityDbContext).Assembly);
    }
}
