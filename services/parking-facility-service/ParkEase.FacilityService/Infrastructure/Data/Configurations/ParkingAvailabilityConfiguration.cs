using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParkEase.FacilityService.Domain.Entities;

namespace ParkEase.FacilityService.Infrastructure.Data.Configurations;

public class ParkingAvailabilityConfiguration : IEntityTypeConfiguration<ParkingAvailability>
{
    public void Configure(EntityTypeBuilder<ParkingAvailability> builder)
    {
        builder.ToTable("ParkingAvailabilities", t =>
        {
            t.HasCheckConstraint("CK_ParkingAvailabilities_Capacity", "[TotalCapacity] > 0");
            t.HasCheckConstraint("CK_ParkingAvailabilities_Spaces", "[AvailableSpaces] >= 0 AND [AvailableSpaces] <= [TotalCapacity]");
        });

        builder.HasKey(a => a.Id);

        builder.Property(a => a.RowVersion)
            .IsRowVersion();

        builder.Property(a => a.UpdatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.HasIndex(a => a.FacilityId)
            .IsUnique();

        builder.HasOne(a => a.Facility)
            .WithOne(f => f.Availability)
            .HasForeignKey<ParkingAvailability>(a => a.FacilityId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
