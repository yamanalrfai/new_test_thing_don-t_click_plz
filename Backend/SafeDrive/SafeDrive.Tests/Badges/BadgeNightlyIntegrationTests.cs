using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Enums.User;
using SafeDrive.Infra.Data;
using SafeDrive.Infra.Jobs;
using SafeDrive.Infra.Repository;
using SafeDrive.Infra.Service;

namespace SafeDrive.Tests.Badges;

public sealed class BadgeNightlyIntegrationTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _context;

    public BadgeNightlyIntegrationTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new AppDbContext(options);
        _context.Database.EnsureCreated();
    }

    [Fact]
    public async Task NightlyJob_RecalculatesScoresAwardsAllThreeBadgesNotifiesOnceAndDeduplicatesOnReRun()
    {
        var nowUtc = DateTime.UtcNow;
        var todayUtc = DateTime.SpecifyKind(nowUtc.Date, DateTimeKind.Utc);
        var earlierThisMonthUtc = todayUtc.Day > 1
            ? todayUtc.AddDays(-1)
            : todayUtc;

        var driverRole = new Role { Id = 1, Name = UserRoles.Driver };
        var vehicle = new Vehicle
        {
            Id = 1,
            PlateNumber = "SD-BADGE-01",
            Model = "Toyota Corolla",
            Type = VehicleType.Car,
            Year = 2024,
            IsActive = true
        };

        // Driver 1: Smooth Driver + Clean Month (score 96, no harsh braking, >30 days tenure)
        var cleanSmoothDriver = new User
        {
            Id = 1,
            RoleId = 1,
            Role = driverRole,
            FullName = "Clean Smooth Driver",
            Email = "driver1@safedrive.test",
            PhoneNumber = "+962790000001",
            PasswordHash = "hash",
            IsActive = true,
            Status = UserStatus.Active,
            JoinedAt = todayUtc.AddDays(-60)
        };

        // Driver 2: Most Improved (started month at 60, recent clean trips push today's 30-day score to 100 -> +40 gain),
        // but has a HarshBraking event this week so NOT Smooth Driver, and has 60 score in history so NOT Clean Month.
        var improvedDriver = new User
        {
            Id = 2,
            RoleId = 1,
            Role = driverRole,
            FullName = "Improved Driver",
            Email = "driver2@safedrive.test",
            PhoneNumber = "+962790000002",
            PasswordHash = "hash",
            IsActive = true,
            Status = UserStatus.Active,
            JoinedAt = todayUtc.AddDays(-60)
        };

        _context.Roles.Add(driverRole);
        _context.Vehicles.Add(vehicle);
        _context.Users.AddRange(cleanSmoothDriver, improvedDriver);

        _context.Trips.AddRange(
            new Trip
            {
                Id = 101,
                DriverId = 1,
                VehicleId = 1,
                StartedAt = nowUtc.AddDays(-2).AddHours(-1),
                EndedAt = nowUtc.AddDays(-2),
                DistanceKm = 40m,
                Score = 96m,
                Status = TripStatus.Completed
            },
            new Trip
            {
                Id = 102,
                DriverId = 2,
                VehicleId = 1,
                StartedAt = nowUtc.AddDays(-1).AddHours(-1),
                EndedAt = nowUtc.AddDays(-1),
                DistanceKm = 50m,
                Score = 92m,
                Status = TripStatus.Completed
            });

        _context.DrivingEvents.Add(new DrivingEvent
        {
            Id = 201,
            TripId = 102,
            Type = EventType.HarshBraking,
            Severity = SeverityLevel.Medium,
            SpeedKmh = 65,
            Latitude = 31.95,
            Longitude = 35.91,
            OccurredAt = nowUtc.AddDays(-1).AddMinutes(-20),
            ReviewStatus = EventReviewStatus.New
        });

        _context.DriverScoreHistories.AddRange(
            new DriverScoreHistory
            {
                DriverId = 1,
                Date = todayUtc.AddDays(-15),
                Score = 94m,
                RiskLevel = RiskLevel.Low
            },
            new DriverScoreHistory
            {
                DriverId = 2,
                Date = earlierThisMonthUtc == todayUtc ? todayUtc.AddDays(-1) : earlierThisMonthUtc,
                Score = 60m,
                RiskLevel = RiskLevel.Medium
            });

        await _context.SaveChangesAsync();

        var userRepo = new UserRepository(_context);
        var tripRepo = new TripRepository(_context);
        var eventRepo = new DrivingEventRepository(_context);
        var historyRepo = new ScoreHistoryRepository(_context);
        var notificationRepo = new NotificationRepository(_context);
        var notificationService = new NotificationService(notificationRepo);
        var badgeRepo = new BadgeRepository(_context);
        var driverBadgeRepo = new DriverBadgeRepository(_context);

        var timeProvider = new Mock<TimeProvider>();
        timeProvider.Setup(t => t.GetUtcNow()).Returns(new DateTimeOffset(nowUtc, TimeSpan.Zero));

        var scoringService = new ScoringService(
            tripRepo,
            eventRepo,
            userRepo,
            historyRepo,
            notificationRepo);

        var badgeService = new BadgeService(
            badgeRepo,
            driverBadgeRepo,
            userRepo,
            tripRepo,
            eventRepo,
            historyRepo,
            notificationService,
            timeProvider.Object,
            NullLogger<BadgeService>.Instance);

        var nightlyJob = new NightlyScoreRecalculationJob(scoringService, badgeService);

        // First nightly run: recalculates scores/history, seeds default badges, awards badges & creates notifications
        await nightlyJob.ExecuteAsync();

        var driver1Badges = await badgeService.GetMyBadgesAsync(1);
        var driver2Badges = await badgeService.GetMyBadgesAsync(2);
        var driver1Notifications = await notificationService.GetMineAsync(1);
        var driver2Notifications = await notificationService.GetMineAsync(2);

        Assert.Contains(driver1Badges, b => b.BadgeName == BadgeNames.SmoothDriver);
        Assert.Contains(driver1Badges, b => b.BadgeName == BadgeNames.CleanMonth);
        Assert.DoesNotContain(driver2Badges, b => b.BadgeName == BadgeNames.SmoothDriver);
        Assert.DoesNotContain(driver2Badges, b => b.BadgeName == BadgeNames.CleanMonth);

        if (todayUtc.Day > 1)
        {
            Assert.Contains(driver2Badges, b => b.BadgeName == BadgeNames.MostImproved);
            Assert.Single(driver2Notifications);
        }

        Assert.Equal(driver1Badges.Count, driver1Notifications.Count);

        var firstRunBadgeCount = await _context.DriverBadges.CountAsync();
        var firstRunNotificationCount = await _context.Notifications.CountAsync();

        // Second nightly run in the same period: idempotent, zero duplicate awards or notifications
        await nightlyJob.ExecuteAsync();

        Assert.Equal(firstRunBadgeCount, await _context.DriverBadges.CountAsync());
        Assert.Equal(firstRunNotificationCount, await _context.Notifications.CountAsync());
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }
}
