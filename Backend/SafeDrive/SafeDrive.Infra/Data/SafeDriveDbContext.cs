using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums;
using SafeDrive.Infra.Data.Configurations;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace SafeDrive.Infra.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(
            DbContextOptions<AppDbContext> options)
            : base(options)
        { 
        }
        public DbSet<CoachingSession> CoachingSessions
            => Set<CoachingSession>();

        public DbSet<Notification> Notifications
            => Set<Notification>();


public DbSet<User> Users
    => Set<User>();

public DbSet<DriverScoreHistory> DriverScoreHistories
    => Set<DriverScoreHistory>();

public DbSet<CoachingSessionEvent> CoachingSessionEvents
    => Set<CoachingSessionEvent>();

        public DbSet<Role> Roles => Set<Role>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfigurationsFromAssembly(
                typeof(AppDbContext).Assembly);
        }


    }
}
