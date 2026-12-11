using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SafeDrive.Core.Entities;

namespace SafeDrive.Infra.Data.Configurations;

public class TripConfiguration : IEntityTypeConfiguration<Trip>
{
    public void Configure(EntityTypeBuilder<Trip> builder)
    {
        builder.Property(t => t.DistanceKm).HasPrecision(10, 2);
        builder.Property(t => t.Score).HasPrecision(5, 2);

        builder.Property(t => t.Status)
               .HasConversion<string>()
               .HasMaxLength(20)
               .IsRequired();

        builder.HasIndex(t => t.DriverId)
              .IsUnique()
              .HasFilter("\"Status\" = 'InProgress'");

        builder.HasOne(t => t.Driver)
               .WithMany()
               .HasForeignKey(t => t.DriverId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.Vehicle)
               .WithMany(v => v.Trips)
               .HasForeignKey(t => t.VehicleId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}