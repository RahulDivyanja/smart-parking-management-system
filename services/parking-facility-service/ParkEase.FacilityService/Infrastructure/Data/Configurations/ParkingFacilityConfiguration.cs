using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParkEase.FacilityService.Domain.Entities;

namespace ParkEase.FacilityService.Infrastructure.Data.Configurations;

public class ParkingFacilityConfiguration : IEntityTypeConfiguration<ParkingFacility>
{
    public void Configure(EntityTypeBuilder<ParkingFacility> builder)
    {
        builder.ToTable("ParkingFacilities");

        builder.HasKey(f => f.Id);

        builder.Property(f => f.OwnerId)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(f => f.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(f => f.Description)
            .HasMaxLength(1000);

        builder.Property(f => f.Address)
            .IsRequired()
            .HasMaxLength(300);

        builder.Property(f => f.City)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(f => f.Latitude)
            .HasPrecision(9, 6);

        builder.Property(f => f.Longitude)
            .HasPrecision(9, 6);

        builder.Property(f => f.ContactPhone)
            .IsRequired()
            .HasMaxLength(30);

        builder.Property(f => f.ContactEmail)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(f => f.ApprovalStatus)
            .IsRequired();

        builder.Property(f => f.IsActive)
            .HasDefaultValue(true);

        builder.Property(f => f.RejectionReason)
            .HasMaxLength(500);

        builder.Property(f => f.ReviewedBy)
            .HasMaxLength(450);

        builder.Property(f => f.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.Property(f => f.UpdatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.HasIndex(f => f.OwnerId);
        builder.HasIndex(f => f.City);
        builder.HasIndex(f => new { f.ApprovalStatus, f.IsActive });
        builder.HasIndex(f => new { f.Latitude, f.Longitude });
    }
}
