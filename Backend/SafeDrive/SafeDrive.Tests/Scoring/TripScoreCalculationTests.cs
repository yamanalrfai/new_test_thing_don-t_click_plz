using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums;
using SafeDrive.Infra.Data;
using SafeDrive.Infra.Service;
using SafeDrive.Infra.Repository;

namespace SafeDrive.Tests.Scoring;

public sealed class TripScoreCalculationTests : IDisposable
{
    private readonly SqliteConnection connection;
    private readonly AppDbContext context;
    private readonly ScoringService service;

    public TripScoreCalculationTests()
    {
        connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        context = new AppDbContext(options);
        context.Database.EnsureCreated();
        service = new ScoringService(
    new TripRepository(context),
    new DrivingEventRepository(context),
    new UserRepository(context));
    }

    [Fact]
    public async Task CalculateTripScoreAsync_AppliesRulesMultipliersAndDismissal()
    {
        AddTrip();
        context.ScoreRules.AddRange(
            new ScoreRule { Id = 1, EventType = EventType.Speeding, PenaltyPoints = 10, IsActive = true },
            new ScoreRule { Id = 2, EventType = EventType.PhoneUse, PenaltyPoints = 50, IsActive = false });
        context.DrivingEvents.AddRange(
            new DrivingEvent { Id = 1, TripId = 1, Type = EventType.Speeding, Severity = SeverityLevel.Medium },
            new DrivingEvent { Id = 2, TripId = 1, Type = EventType.PhoneUse, Severity = SeverityLevel.High, ReviewStatus = EventReviewStatus.Dismissed });
        await context.SaveChangesAsync();

        var score = await service.CalculateTripScoreAsync(1);

        Assert.Equal(80m, score);
    }

    [Fact]
    public async Task CalculateTripScoreAsync_WithNoEventsReturns100_AndClampsAtZero()
    {
        AddTrip();
        await context.SaveChangesAsync();

        var scoreWithoutEvents = await service.CalculateTripScoreAsync(1);

        context.ScoreRules.Add(new ScoreRule
        {
            Id = 1,
            EventType = EventType.Speeding,
            PenaltyPoints = 50,
            IsActive = true
        });
        context.DrivingEvents.Add(new DrivingEvent
        {
            Id = 1,
            TripId = 1,
            Type = EventType.Speeding,
            Severity = SeverityLevel.High
        });
        await context.SaveChangesAsync();

        var scoreWithExcessivePenalties = await service.CalculateTripScoreAsync(1);

        Assert.Equal(100m, scoreWithoutEvents);
        Assert.Equal(0m, scoreWithExcessivePenalties);
    }

    private void AddTrip()
    {
        context.Roles.Add(new Role { Id = 1, Name = "Driver" });
        context.Users.Add(new User
        {
            Id = 1,
            RoleId = 1,
            FullName = "Test Driver",
            Email = "driver@test.com",
            PhoneNumber = "0790000000",
            PasswordHash = "hash",
            IsActive = true,
            MustChangePassword = false
        });
        context.Vehicles.Add(new Vehicle
        {
            Id = 1,
            PlateNumber = "TEST-001",
            Model = "Test Vehicle",
            Type = VehicleType.Car,
            Year = 2024
        });
        context.Trips.Add(new Trip
        {
            Id = 1,
            DriverId = 1,
            VehicleId = 1,
            StartedAt = DateTime.UtcNow.AddHours(-1),
            EndedAt = DateTime.UtcNow,
            DistanceKm = 10,
            Status = TripStatus.Completed
        });
    }

    public void Dispose()
    {
        context.Dispose();
        connection.Dispose();
    }
}
