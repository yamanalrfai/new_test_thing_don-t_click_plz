using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums;
using SafeDrive.Infra.Data;
using SafeDrive.Infra.Repository;
using Xunit;

namespace SafeDrive.Tests.Dashboard;

// Complements the existing ActiveDriversKpiTests.cs; do not replace that file.
public sealed class DashboardKpiRepositoryTests : IAsyncLifetime
{
    private static readonly DateTime NowUtc =
        new(2026, 12, 9, 8, 0, 0, DateTimeKind.Utc);

    private SqliteConnection _connection = null!;
    private AppDbContext _db = null!;
    private DashboardKpiRepository _repo = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;
        _db = new AppDbContext(options);

        // Only the tables needed by these tests. Do not invoke demo seeding.
        await _db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE "Roles" (
                "Id" INTEGER PRIMARY KEY,
                "Name" TEXT NOT NULL
            );
            """);
        await _db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE "Users" (
                "Id" INTEGER PRIMARY KEY,
                "RoleId" INTEGER NOT NULL,
                "FullName" TEXT NOT NULL,
                "Email" TEXT NOT NULL,
                "PhoneNumber" TEXT NOT NULL,
                "PasswordHash" TEXT NOT NULL,
                "LicenceNumber" TEXT NULL,
                "ImageURL" TEXT NULL,
                "JoinedAt" TEXT NULL,
                "CurrentScore" TEXT NULL,
                "RiskLevel" TEXT NOT NULL,
                "IsActive" INTEGER NOT NULL,
                "MustChangePassword" INTEGER NOT NULL,
                "TokenVersion" INTEGER NOT NULL DEFAULT 0,
                "Status" INTEGER NOT NULL
            );
            """);
        await _db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE "Trips" (
                "Id" INTEGER PRIMARY KEY,
                "DriverId" INTEGER NOT NULL,
                "VehicleId" INTEGER NOT NULL,
                "StartedAt" TEXT NOT NULL,
                "EndedAt" TEXT NULL,
                "DistanceKm" TEXT NOT NULL,
                "Score" TEXT NOT NULL,
                "Status" TEXT NOT NULL
            );
            """);
        await _db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE "DrivingEvents" (
                "Id" INTEGER PRIMARY KEY,
                "TripId" INTEGER NOT NULL,
                "Type" TEXT NOT NULL,
                "Severity" TEXT NOT NULL,
                "SpeedKmh" REAL NOT NULL,
                "Latitude" REAL NOT NULL,
                "Longitude" REAL NOT NULL,
                "OccurredAt" TEXT NOT NULL,
                "ReviewStatus" TEXT NOT NULL,
                "DisputeReason" TEXT NULL,
                "ReviewNote" TEXT NULL,
                "ReviewedById" INTEGER NULL,
                "ReviewedAt" TEXT NULL
            );
            """);

        _db.Roles.AddRange(
            new Role { Id = 1, Name = UserRoles.Admin },
            new Role { Id = 2, Name = UserRoles.SafetyManger },
            new Role { Id = 3, Name = UserRoles.Driver });
        await _db.SaveChangesAsync();
        _repo = new DashboardKpiRepository(_db);
    }

    [Fact]
    public async Task ActiveDrivers_ExcludesInactiveAndNonDriverAccounts()
    {
        _db.Users.AddRange(
            Driver(1, 90m),
            Driver(2, 70m, active: false),
            Driver(3, 60m, roleId: 2),
            Driver(4, 50m)); // No trip.
        _db.Trips.AddRange(
            Trip(1, 1, NowUtc.AddDays(-2)),
            Trip(2, 1, NowUtc.AddDays(-1)),
            Trip(3, 2, NowUtc.AddDays(-1)),
            Trip(4, 3, NowUtc.AddDays(-1)));
        await _db.SaveChangesAsync();

        var result = await _repo.CountActiveDriversAsync(
            NowUtc.AddDays(-30), NowUtc);

        Assert.Equal(1, result);
    }

    [Fact]
    public async Task FleetAverage_UsesOneCurrentScorePerActiveDriver()
    {
        _db.Users.AddRange(
            Driver(1, 90m),
            Driver(2, 70m),
            Driver(3, null, risk: RiskLevel.NoData),
            Driver(4, 10m, active: false),
            Driver(5, 0m, roleId: 1),
            Driver(6, 100m)); // No trip in the window.
        _db.Trips.AddRange(
            Trip(1, 1, NowUtc.AddDays(-1)),
            Trip(2, 1, NowUtc.AddDays(-2)),
            Trip(3, 1, NowUtc.AddDays(-3)),
            Trip(4, 2, NowUtc.AddDays(-4)),
            Trip(5, 3, NowUtc.AddDays(-1)),
            Trip(6, 4, NowUtc.AddDays(-1)),
            Trip(7, 5, NowUtc.AddDays(-1)),
            Trip(8, 6, NowUtc.AddDays(-40)));
        await _db.SaveChangesAsync();

        var result = await _repo.GetFleetAverageScoreAsync(
            NowUtc.AddDays(-30), NowUtc);

        Assert.Equal(80m, result); // (90 + 70) / 2, NOT average by trip.
    }

    [Fact]
    public async Task FleetAverage_NoEligibleScores_ReturnsZero()
    {
        _db.Users.Add(Driver(1, null, risk: RiskLevel.NoData));
        _db.Trips.Add(Trip(1, 1, NowUtc.AddDays(-1)));
        await _db.SaveChangesAsync();

        var result = await _repo.GetFleetAverageScoreAsync(
            NowUtc.AddDays(-30), NowUtc);

        Assert.Equal(0m, result);
    }

    [Fact]
    public async Task HighRisk_CountsOnlyActiveDriversWithHighRisk()
    {
        _db.Users.AddRange(
            Driver(1, 40m, risk: RiskLevel.High),
            Driver(2, 55m, risk: RiskLevel.High),
            Driver(3, 30m, risk: RiskLevel.High, active: false),
            Driver(4, 20m, risk: RiskLevel.High, roleId: 2),
            Driver(5, 70m, risk: RiskLevel.Medium),
            Driver(6, null, risk: RiskLevel.NoData));
        await _db.SaveChangesAsync();

        var result = await _repo.CountHighRiskDriversAsync();

        Assert.Equal(2, result);
    }

    [Fact]
    public async Task EventsThisWeek_IncludesAllExceptDismissed_WithinUtcWindow()
    {
        var sundayUtc = new DateTime(2026, 12, 6, 0, 0, 0, DateTimeKind.Utc);
        _db.DrivingEvents.AddRange(
            Event(1, sundayUtc, EventReviewStatus.New),
            Event(2, sundayUtc.AddHours(1), EventReviewStatus.Reviewed),
            Event(3, sundayUtc.AddHours(2), EventReviewStatus.Disputed),
            Event(4, sundayUtc.AddHours(3), EventReviewStatus.Accepted),
            Event(5, sundayUtc.AddHours(4), EventReviewStatus.Dismissed),
            Event(6, sundayUtc.AddTicks(-1), EventReviewStatus.New),
            Event(7, NowUtc.AddSeconds(1), EventReviewStatus.New));
        await _db.SaveChangesAsync();

        var result = await _repo.CountEventsThisWeekAsync(sundayUtc, NowUtc);

        Assert.Equal(4, result);
    }

    [Fact]
    public async Task EventsThisWeek_NoEvents_ReturnsZero()
    {
        var sundayUtc = new DateTime(2026, 12, 6, 0, 0, 0, DateTimeKind.Utc);

        var result = await _repo.CountEventsThisWeekAsync(sundayUtc, NowUtc);

        Assert.Equal(0, result);
    }

    private static User Driver(
        int id,
        decimal? score,
        RiskLevel risk = RiskLevel.Low,
        bool active = true,
        int roleId = 3) => new()
        {
            Id = id,
            RoleId = roleId,
            FullName = $"User {id}",
            Email = $"driver{id}@example.com",
            PhoneNumber = "0790000000",
            PasswordHash = "test-only-hash",
            IsActive = active,
            MustChangePassword = false,
            CurrentScore = score,
            RiskLevel = risk
        };

    private static Trip Trip(int id, int driverId, DateTime startedAt) => new()
    {
        Id = id,
        DriverId = driverId,
        VehicleId = 1,
        StartedAt = startedAt,
        Status = TripStatus.Completed,
        Score = 100m,
        DistanceKm = 10m
    };

    private static DrivingEvent Event(
        int id, DateTime at, EventReviewStatus status) => new()
        {
            Id = id,
            TripId = 1,
            Type = EventType.Speeding,
            Severity = SeverityLevel.Low,
            SpeedKmh = 70,
            Latitude = 31.95,
            Longitude = 35.91,
            OccurredAt = at,
            ReviewStatus = status
        };

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
