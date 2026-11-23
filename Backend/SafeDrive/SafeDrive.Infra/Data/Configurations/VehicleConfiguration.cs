using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SafeDrive.Core.Entities;

namespace SafeDrive.Infra.Data.Configurations;

public class VehicleConfiguration : IEntityTypeConfiguration<Vehicle>
{
    public void Configure(EntityTypeBuilder<Vehicle> builder)
    {
        builder.HasIndex(v => v.PlateNumber).IsUnique();

        builder.Property(v => v.PlateNumber)
               .HasMaxLength(20)
               .IsRequired();

        builder.Property(v => v.Model)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(v => v.Type)
               .HasConversion<string>()
               .HasMaxLength(20)
               .IsRequired();
    }
}