using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums;
using SafeDrive.Infra.Data;
using SafeDrive.Infra.Repository;

namespace SafeDrive.Tests.Dashboard;

public class DrivingEventFilterRepositoryTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _context;
    private readonly DrivingEventRepository _repository;

    public DrivingEventFilterRepositoryTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new AppDbContext(options);
        _context.Database.EnsureCreated();

        _context.Roles.Add(new Role { Id = 1, Name = UserRoles.Driver });
        _context.Users.AddRange(
            CreateDriver(1, "d1@safedrive.test"),
            CreateDriver(2, "d2@safedrive.test"));
        _context.Vehicles.Add(new Vehicle
        {
            Id = 1,
            PlateNumber = "SD-100",
            Model = "Corolla",
            Type = VehicleType.Car,
            Year = 2023,
            IsActive = true
        });
        _context.Trips.AddRange(
            CreateTrip(1, driverId: 1),
            CreateTrip(2, driverId: 2));
        _context.SaveChanges();

        _repository = new DrivingEventRepository(_context);
    }

    [Fact]
    public async Task GetByFilterAsync_ExcludesDismissedAndOutOfRangeByDefault()
    {
        var now = new DateTime(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);
        var from = now.AddDays(-30);

        _context.DrivingEvents.AddRange(
            CreateEvent(1, EventType.Speeding, SeverityLevel.High, now.AddDays(-2), EventReviewStatus.New),
            CreateEvent(1, EventType.HarshBraking, SeverityLevel.Medium, now.AddDays(-5), EventReviewStatus.Accepted),
            CreateEvent(1, EventType.PhoneUse, SeverityLevel.High, now.AddDays(-3), EventReviewStatus.Dismissed),
            CreateEvent(2, EventType.SharpTurn, SeverityLevel.Low, now.AddDays(-35), EventReviewStatus.New));
        await _context.SaveChangesAsync();

        var result = await _repository.GetByFilterAsync(from, now);

        Assert.Equal(2, result.Count);
        Assert.DoesNotContain(result, e => e.ReviewStatus == EventReviewStatus.Dismissed);
    }

    [Fact]
    public async Task GetByFilterAsync_AppliesDriverSeverityAndIncludeDismissedFilters()
    {
        var now = new DateTime(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);
        var from = now.AddDays(-30);

        _context.DrivingEvents.AddRange(
            CreateEvent(1, EventType.Speeding, SeverityLevel.High, now.AddDays(-2), EventReviewStatus.New),
            CreateEvent(1, EventType.PhoneUse, SeverityLevel.High, now.AddDays(-3), EventReviewStatus.Dismissed),
            CreateEvent(1, EventType.HarshBraking, SeverityLevel.Low, now.AddDays(-4), EventReviewStatus.New),
            CreateEvent(2, EventType.Speeding, SeverityLevel.High, now.AddDays(-2), EventReviewStatus.New));
        await _context.SaveChangesAsync();

        var driver1HighNonDismissed = await _repository.GetByFilterAsync(
            from, now, driverId: 1, severity: SeverityLevel.High, includeDismissed: false);

        Assert.Single(driver1HighNonDismissed);
        Assert.Equal(EventType.Speeding, driver1HighNonDismissed[0].Type);

        var driver1HighAll = await _repository.GetByFilterAsync(
            from, now, driverId: 1, severity: SeverityLevel.High, includeDismissed: true);

        Assert.Equal(2, driver1HighAll.Count);
    }

    private static User CreateDriver(int id, string email) => new()
    {
        Id = id,
        RoleId = 1,
        FullName = $"Driver {id}",
        Email = email,
        PhoneNumber = $"+96279000000{id}",
        PasswordHash = "hash",
        IsActive = true
    };

    private static Trip CreateTrip(int id, int driverId) => new()
    {
        Id = id,
        DriverId = driverId,
        VehicleId = 1,
        StartedAt = new DateTime(2026, 11, 1, 8, 0, 0, DateTimeKind.Utc),
        EndedAt = new DateTime(2026, 11, 1, 9, 0, 0, DateTimeKind.Utc),
        DistanceKm = 25m,
        Score = 80m,
        Status = TripStatus.Completed
    };

    private static DrivingEvent CreateEvent(
        int tripId,
        EventType type,
        SeverityLevel severity,
        DateTime occurredAt,
        EventReviewStatus status) => new()
        {
            TripId = tripId,
            Type = type,
            Severity = severity,
            SpeedKmh = 95,
            Latitude = 31.95,
            Longitude = 35.91,
            OccurredAt = occurredAt,
            ReviewStatus = status
        };

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }
}
