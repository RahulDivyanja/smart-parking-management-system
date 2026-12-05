using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParkEase.FacilityService.Domain.Entities;

namespace ParkEase.FacilityService.Infrastructure.Data.Configurations;

public class ParkingRateConfiguration : IEntityTypeConfiguration<ParkingRate>
{
    public void Configure(EntityTypeBuilder<ParkingRate> builder)
    {
        builder.ToTable("ParkingRates", t =>
        {
            t.HasCheckConstraint("CK_ParkingRates_HourlyRate", "[HourlyRate] >= 0");
        });

        builder.HasKey(r => r.Id);

        builder.Property(r => r.HourlyRate)
            .HasPrecision(10, 2);

        builder.Property(r => r.Currency)
            .IsRequired()
            .HasMaxLength(10)
            .HasDefaultValue("USD");

        builder.Property(r => r.DailyMaxRate)
            .HasPrecision(10, 2);

        builder.Property(r => r.IsActive)
            .HasDefaultValue(true);

        builder.Property(r => r.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.Property(r => r.UpdatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.HasIndex(r => new { r.FacilityId, r.IsActive });

        builder.HasOne(r => r.Facility)
            .WithMany(f => f.Rates)
            .HasForeignKey(r => r.FacilityId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
