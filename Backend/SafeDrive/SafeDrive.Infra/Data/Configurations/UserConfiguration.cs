using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SafeDrive.Core.Entities.User;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Infra.Data.Configurations
{
    public class UserConfiguration : IEntityTypeConfiguration<User>
    {
        public void Configure(EntityTypeBuilder<User> builder)
        {

            builder.HasKey(u => u.Id);

            builder.Property(u => u.FullName)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(u => u.Email)
                .IsRequired()
                 .HasMaxLength(255);


            builder.HasIndex(u => u.Email)
                .IsUnique();

            builder.Property(u => u.PhoneNumber)
                .IsRequired()
                .HasMaxLength(20);

            builder.Property(u => u.PasswordHash)
                .IsRequired();

            builder.Property(u => u.TokenVersion).HasDefaultValue(0).IsRequired();

            builder.Property(u => u.MustChangePassword)
                .IsRequired();

            builder.Property(u=>u.Status)
                .IsRequired ();

            builder.Property(u=>u.ImageURL)
                .HasMaxLength(500);
            builder.Property(u => u.CurrentScore)
                .HasPrecision(5, 2);

            builder.Property(u => u.RiskLevel)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            builder.Property(u => u.IsActive)
                .IsRequired();


            builder.Property(u => u.LicenceNumber)
            .HasMaxLength(50);

            builder.HasIndex(u => u.LicenceNumber)
                .IsUnique()
                .HasFilter("\"LicenceNumber\" IS NOT NULL");

        }
    }
}
