using SafeDrive.Core.Entities;
using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;


namespace SafeDrive.Infra.Data.Configurations;

public class CoachingSessionConfiguration
    : IEntityTypeConfiguration<CoachingSession>
{
    public void Configure(
        EntityTypeBuilder<CoachingSession> builder)
    {
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Topic)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(c => c.Notes)
            .HasMaxLength(2000);

        builder.Property(c => c.ScheduledAt)
            .IsRequired();

        builder.Property(c => c.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.HasOne(c => c.Driver)
            .WithMany()
            .HasForeignKey(c => c.DriverId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.Manager)
            .WithMany()
            .HasForeignKey(c => c.ManagerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(c => c.CoachingSessionEvents)
            .WithOne(e => e.CoachingSession)
            .HasForeignKey(e => e.CoachingSessionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(c => c.DriverId);
        builder.HasIndex(c => c.ManagerId);
        builder.HasIndex(c => c.ScheduledAt);
    }
}
