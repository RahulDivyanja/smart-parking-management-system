using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParkEase.FacilityService.Domain.Entities;

namespace ParkEase.FacilityService.Infrastructure.Data.Configurations;

public class FacilityOperatingHourConfiguration : IEntityTypeConfiguration<FacilityOperatingHour>
{
    public void Configure(EntityTypeBuilder<FacilityOperatingHour> builder)
    {
        builder.ToTable("FacilityOperatingHours");

        builder.HasKey(h => h.Id);

        builder.Property(h => h.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.Property(h => h.UpdatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.HasIndex(h => new { h.FacilityId, h.DayOfWeek })
            .IsUnique();

        builder.HasOne(h => h.Facility)
            .WithMany(f => f.OperatingHours)
            .HasForeignKey(h => h.FacilityId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
