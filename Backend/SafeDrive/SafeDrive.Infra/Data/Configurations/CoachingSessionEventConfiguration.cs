using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SafeDrive.Core.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Infra.Data.Configurations
{
    public class CoachingSessionEventConfiguration : IEntityTypeConfiguration<CoachingSessionEvent>
    {
        public void Configure(
        EntityTypeBuilder<CoachingSessionEvent> builder)
        {
            builder.HasKey(x => new { x.CoachingSessionId, x.DrivingEventId });

            builder.HasOne(x => x.DrivingEvent)
                .WithMany()
                .HasForeignKey(x => x.DrivingEventId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
