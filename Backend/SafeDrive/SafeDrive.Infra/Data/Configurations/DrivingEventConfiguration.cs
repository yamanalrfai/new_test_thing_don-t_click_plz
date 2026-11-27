using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SafeDrive.Core.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Infra.Data.Configurations;

public class DrivingEventConfiguration
    : IEntityTypeConfiguration<DrivingEvent>
{
    public void Configure(
        EntityTypeBuilder<DrivingEvent> builder)
    {
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Type)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(e => e.Severity)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(e => e.ReviewStatus)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(e => e.DisputeReason)
            .HasMaxLength(500);

        builder.Property(e => e.ReviewNote)
            .HasMaxLength(500);

        builder.HasOne(e => e.Trip)
            .WithMany(t => t.DrivingEvents)
            .HasForeignKey(e => e.TripId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.ReviewedBy)
            .WithMany()
            .HasForeignKey(e => e.ReviewedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(e => e.CoachingSessionEvents)
            .WithOne(c => c.DrivingEvent)
            .HasForeignKey(c => c.DrivingEventId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => e.TripId);
        builder.HasIndex(e => e.OccurredAt);
        builder.HasIndex(e => e.ReviewStatus);
    }
}