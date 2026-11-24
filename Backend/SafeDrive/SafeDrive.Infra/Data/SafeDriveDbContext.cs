using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Entities.User;

namespace SafeDrive.Infra.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // Member 2 (Vehicle & Trip)
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Trip> Trips => Set<Trip>();

    // Teammates' entities
    public DbSet<CoachingSession> CoachingSessions => Set<CoachingSession>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<User> Users => Set<User>();
    public DbSet<DriverScoreHistory> DriverScoreHistories => Set<DriverScoreHistory>();
    public DbSet<CoachingSessionEvent> CoachingSessionEvents => Set<CoachingSessionEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(AppDbContext).Assembly);
    }
}
