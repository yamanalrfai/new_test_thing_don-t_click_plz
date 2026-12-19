using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SafeDrive.Core.Entities;

namespace SafeDrive.Infra.Data.Configurations;

public class DriverBadgeConfiguration : IEntityTypeConfiguration<DriverBadge>
{
    public void Configure(EntityTypeBuilder<DriverBadge> builder)
    {
        builder.HasKey(db => db.Id);

        builder.Property(db => db.AwardPeriod)
            .IsRequired()
            .HasMaxLength(32);

        builder.Property(db => db.EarnedAt)
            .IsRequired();

        builder.HasOne(db => db.Driver)
            .WithMany()
            .HasForeignKey(db => db.DriverId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(db => db.Badge)
            .WithMany(b => b.DriverBadges)
            .HasForeignKey(db => db.BadgeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(db => new { db.DriverId, db.BadgeId, db.AwardPeriod })
            .IsUnique();

        builder.HasIndex(db => db.EarnedAt);
    }
}
