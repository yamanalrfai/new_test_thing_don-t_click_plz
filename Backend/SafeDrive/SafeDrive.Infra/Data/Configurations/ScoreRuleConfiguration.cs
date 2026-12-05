using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SafeDrive.Core.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Infra.Data.Configurations;

public class ScoreRuleConfiguration
    : IEntityTypeConfiguration<ScoreRule>
{
    public void Configure(
        EntityTypeBuilder<ScoreRule> builder)
    {
        builder.HasKey(r => r.Id);

        builder.Property(r => r.EventType)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.HasIndex(r => r.EventType)
            .IsUnique()
            .HasFilter("IsActive= 1");

        builder.Property(r => r.PenaltyPoints)
            .IsRequired();

        builder.Property(r => r.IsActive)
            .IsRequired();
    }
}
