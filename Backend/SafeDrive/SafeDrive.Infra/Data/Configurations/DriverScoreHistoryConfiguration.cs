using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SafeDrive.Core.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Infra.Data.Configurations
{
    public class DriverScoreHistoryConfiguration : IEntityTypeConfiguration<DriverScoreHistory>
    {
        public void Configure(
        EntityTypeBuilder<DriverScoreHistory> builder)
        {
            builder.HasKey(h => h.Id);

            builder.Property(h => h.Date)
                .HasColumnType("date")
                .IsRequired();

            builder.Property(h => h.Score)
                .IsRequired();

            builder.Property(h => h.RiskLevel)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            builder.HasOne(h => h.Driver)
                .WithMany()
                .HasForeignKey(h => h.DriverId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(h => new { h.DriverId, h.Date })
                .IsUnique();
        }
    }
}
