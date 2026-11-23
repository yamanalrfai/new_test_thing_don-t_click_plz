using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.Entities;

namespace SafeDrive.Infra.Data;

public class SafeDriveDbContext(DbContextOptions<SafeDriveDbContext> options) : DbContext(options)
{
    public DbSet<Vehicle> Vehicles { get; set; } = null!;
    public DbSet<Trip> Trips { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SafeDriveDbContext).Assembly);
    }
}
