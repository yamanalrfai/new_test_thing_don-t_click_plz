
using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using SafeDrive.Infra.Data.Configurations;
using UserEntity = SafeDrive.Core.Entities.User.User;
using RoleEntity = SafeDrive.Core.Entities.User.Role;

namespace SafeDrive.Infra.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(
        DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    // User & Role
    public DbSet<UserEntity> Users
        => Set<UserEntity>();

    public DbSet<RoleEntity> Roles
        => Set<RoleEntity>();

    // Vehicle & Trip
    public DbSet<Vehicle> Vehicles
        => Set<Vehicle>();

    public DbSet<Trip> Trips
        => Set<Trip>();

    public DbSet<DrivingEvent> DrivingEvents
    => Set<DrivingEvent>();

    public DbSet<ScoreRule> ScoreRules
        => Set<ScoreRule>();

    // Coaching & Notifications
    public DbSet<CoachingSession> CoachingSessions
        => Set<CoachingSession>();

    public DbSet<Notification> Notifications
        => Set<Notification>();

    // Scoring & Coaching Events
    public DbSet<DriverScoreHistory> DriverScoreHistories
        => Set<DriverScoreHistory>();

    public DbSet<CoachingSessionEvent> CoachingSessionEvents
        => Set<CoachingSessionEvent>();


    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(AppDbContext).Assembly);
    }
}
