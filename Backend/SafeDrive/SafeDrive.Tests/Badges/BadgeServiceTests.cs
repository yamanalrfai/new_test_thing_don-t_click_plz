using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SafeDrive.Core.DTOs.Notifications;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Enums.User;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using SafeDrive.Infra.Service;

namespace SafeDrive.Tests.Badges;

public class BadgeServiceTests
{
    private static readonly DateTimeOffset FixedNow =
        new(2026, 12, 18, 0, 15, 0, TimeSpan.Zero); // 2026-W51, 2026-12

    private readonly Mock<IBadgeRepository> _badgeRepo = new();
    private readonly Mock<IDriverBadgeRepository> _driverBadgeRepo = new();
    private readonly Mock<IUserRepository> _userRepo = new();
    private readonly Mock<ITripRepository> _tripRepo = new();
    private readonly Mock<IDrivingEventRepository> _eventRepo = new();
    private readonly Mock<IScoreHistoryRepository> _historyRepo = new();
    private readonly Mock<INotificationService> _notificationService = new();
    private readonly Mock<TimeProvider> _timeProvider = new();

    private readonly List<Badge> _badges =
    [
        new Badge { Id = 1, Name = BadgeNames.SmoothDriver, Description = "Zero harsh braking.", Icon = "shield-check" },
        new Badge { Id = 2, Name = BadgeNames.CleanMonth, Description = "Score 90+ for 30 days.", Icon = "award" },
        new Badge { Id = 3, Name = BadgeNames.MostImproved, Description = "Highest score improvement.", Icon = "trending-up" }
    ];

    public BadgeServiceTests()
    {
        _timeProvider.Setup(t => t.GetUtcNow()).Returns(FixedNow);
        _badgeRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(() => _badges.ToList());

        _tripRepo.Setup(r => r.GetCompletedTripsForDriverAsync(
                It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync([]);

        _eventRepo.Setup(r => r.GetByFilterAsync(
                It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<int?>(), It.IsAny<SeverityLevel?>(), It.IsAny<bool>()))
            .ReturnsAsync([]);

        _historyRepo.Setup(r => r.GetByDateRangeAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync([]);

        _driverBadgeRepo.Setup(r => r.ExistsAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>()))
            .ReturnsAsync(false);

        _driverBadgeRepo.Setup(r => r.AddAsync(It.IsAny<DriverBadge>()))
            .ReturnsAsync((DriverBadge db) =>
            {
                db.Id = Random.Shared.Next(100, 9999);
                return db;
            });

        _notificationService.Setup(n => n.CreateAsync(
                It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>()))
            .ReturnsAsync((int userId, string title, string msg, string? link) =>
                new NotificationResponseDto(1, userId, title, msg, link, false, FixedNow.UtcDateTime));
    }

    private BadgeService CreateService() => new(
        _badgeRepo.Object,
        _driverBadgeRepo.Object,
        _userRepo.Object,
        _tripRepo.Object,
        _eventRepo.Object,
        _historyRepo.Object,
        _notificationService.Object,
        _timeProvider.Object,
        NullLogger<BadgeService>.Instance);

    [Fact]
    public async Task SmoothDriver_CompletedTripAndZeroHarshBraking_AwardsBadgeAndNotifiesDriver()
    {
        var driver = MakeDriver(10, joinedDaysAgo: 5);
        _userRepo.Setup(r => r.GetUsersByRoleAsync(UserRoles.Driver)).ReturnsAsync([driver]);
        SetupWeeklyTrips(10, MakeCompletedTrip(10, daysAgo: 2));
        SetupWeeklyEvents(10,
            new DrivingEvent { Id = 1, Type = EventType.Speeding, ReviewStatus = EventReviewStatus.New },
            new DrivingEvent { Id = 2, Type = EventType.HarshBraking, ReviewStatus = EventReviewStatus.Dismissed });

        var awarded = await CreateService().EvaluateAndAwardBadgesAsync();

        var badge = Assert.Single(awarded);
        Assert.Equal(10, badge.DriverId);
        Assert.Equal(BadgeNames.SmoothDriver, badge.BadgeName);
        Assert.Equal("2026-W51", badge.AwardPeriod);

        _driverBadgeRepo.Verify(r => r.AddAsync(It.Is<DriverBadge>(b =>
            b.DriverId == 10 && b.BadgeId == 1 && b.AwardPeriod == "2026-W51")), Times.Once);
        _notificationService.Verify(n => n.CreateAsync(
            10,
            It.Is<string>(t => t.Contains(BadgeNames.SmoothDriver)),
            It.Is<string>(m => m.Contains(BadgeNames.SmoothDriver) && m.Contains("2026-W51")),
            "/badges"), Times.Once);
    }

    [Theory]
    [InlineData(EventReviewStatus.New)]
    [InlineData(EventReviewStatus.Reviewed)]
    [InlineData(EventReviewStatus.Disputed)]
    [InlineData(EventReviewStatus.Accepted)]
    public async Task SmoothDriver_WithNonDismissedHarshBraking_DoesNotAward(EventReviewStatus status)
    {
        var driver = MakeDriver(10);
        _userRepo.Setup(r => r.GetUsersByRoleAsync(UserRoles.Driver)).ReturnsAsync([driver]);
        SetupWeeklyTrips(10, MakeCompletedTrip(10, daysAgo: 1));
        SetupWeeklyEvents(10, new DrivingEvent
        {
            Id = 5,
            Type = EventType.HarshBraking,
            ReviewStatus = status
        });

        var awarded = await CreateService().EvaluateAndAwardBadgesAsync();

        Assert.Empty(awarded);
        _notificationService.Verify(n => n.CreateAsync(
            It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>()), Times.Never);
    }

    [Fact]
    public async Task SmoothDriver_WithNoCompletedTripsInLastSevenDays_DoesNotAward()
    {
        var driver = MakeDriver(10);
        _userRepo.Setup(r => r.GetUsersByRoleAsync(UserRoles.Driver)).ReturnsAsync([driver]);

        var awarded = await CreateService().EvaluateAndAwardBadgesAsync();

        Assert.Empty(awarded);
    }

    [Fact]
    public async Task CleanMonth_Score90PlusAcrossWindowWithTenure_AwardsBadgeAndNotifies()
    {
        var driver = MakeDriver(11, joinedDaysAgo: 45);
        _userRepo.Setup(r => r.GetUsersByRoleAsync(UserRoles.Driver)).ReturnsAsync([driver]);
        _tripRepo.Setup(r => r.GetCompletedTripsForDriverAsync(
                11, FixedNow.UtcDateTime.AddDays(-30), FixedNow.UtcDateTime))
            .ReturnsAsync([MakeCompletedTrip(11, daysAgo: 10)]);

        _historyRepo.Setup(r => r.GetByDateRangeAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync([
                MakeHistory(11, daysAgo: 25, score: 92m),
                MakeHistory(11, daysAgo: 10, score: 90m),
                MakeHistory(11, daysAgo: 0, score: 95m)
            ]);

        var awarded = await CreateService().EvaluateAndAwardBadgesAsync();

        var cleanMonth = Assert.Single(awarded, b => b.BadgeName == BadgeNames.CleanMonth);
        Assert.Equal(11, cleanMonth.DriverId);
        Assert.Equal("2026-12", cleanMonth.AwardPeriod);
        _notificationService.Verify(n => n.CreateAsync(
            11,
            It.Is<string>(t => t.Contains(BadgeNames.CleanMonth)),
            It.IsAny<string>(),
            "/badges"), Times.Once);
    }

    [Fact]
    public async Task CleanMonth_AnyDayBelow90OrInsufficientTenure_DoesNotAward()
    {
        var dippedDriver = MakeDriver(11, joinedDaysAgo: 60);
        var brandNewDriver = MakeDriver(12, joinedDaysAgo: 5);
        _userRepo.Setup(r => r.GetUsersByRoleAsync(UserRoles.Driver))
            .ReturnsAsync([dippedDriver, brandNewDriver]);

        _tripRepo.Setup(r => r.GetCompletedTripsForDriverAsync(
                It.IsAny<int>(), FixedNow.UtcDateTime.AddDays(-30), FixedNow.UtcDateTime))
            .ReturnsAsync((int id, DateTime _, DateTime __) => [MakeCompletedTrip(id, daysAgo: 2)]);

        _historyRepo.Setup(r => r.GetByDateRangeAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync([
                MakeHistory(11, daysAgo: 20, score: 94m),
                MakeHistory(11, daysAgo: 5, score: 89.99m),
                MakeHistory(11, daysAgo: 0, score: 96m),
                MakeHistory(12, daysAgo: 3, score: 98m),
                MakeHistory(12, daysAgo: 0, score: 99m)
            ]);

        var awarded = await CreateService().EvaluateAndAwardBadgesAsync();

        Assert.DoesNotContain(awarded, b => b.BadgeName == BadgeNames.CleanMonth);
    }

    [Fact]
    public async Task MostImproved_AwardsSingleDriverWithHighestPositiveGainInCurrentMonth_AndTieBreaksDeterministically()
    {
        var d1 = MakeDriver(1); // gain +15 (70 -> 85)
        var d2 = MakeDriver(2); // gain +20, latest 88 (68 -> 88)
        var d3 = MakeDriver(3); // gain +20, latest 92 (72 -> 92) -> WINNER by higher latest score
        var d4 = MakeDriver(4); // declined (90 -> 75)
        _userRepo.Setup(r => r.GetUsersByRoleAsync(UserRoles.Driver)).ReturnsAsync([d1, d2, d3, d4]);

        _historyRepo.Setup(r => r.GetByDateRangeAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync([
                // November history should be ignored for December Most Improved
                new DriverScoreHistory { Id = 1, DriverId = 1, Date = new DateTime(2026, 11, 25, 0, 0, 0, DateTimeKind.Utc), Score = 40m, RiskLevel = RiskLevel.High },
                new DriverScoreHistory { Id = 2, DriverId = 1, Date = new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc), Score = 70m, RiskLevel = RiskLevel.Medium },
                new DriverScoreHistory { Id = 3, DriverId = 1, Date = new DateTime(2026, 12, 18, 0, 0, 0, DateTimeKind.Utc), Score = 85m, RiskLevel = RiskLevel.Low },

                new DriverScoreHistory { Id = 4, DriverId = 2, Date = new DateTime(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc), Score = 68m, RiskLevel = RiskLevel.Medium },
                new DriverScoreHistory { Id = 5, DriverId = 2, Date = new DateTime(2026, 12, 18, 0, 0, 0, DateTimeKind.Utc), Score = 88m, RiskLevel = RiskLevel.Low },

                new DriverScoreHistory { Id = 6, DriverId = 3, Date = new DateTime(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc), Score = 72m, RiskLevel = RiskLevel.Medium },
                new DriverScoreHistory { Id = 7, DriverId = 3, Date = new DateTime(2026, 12, 18, 0, 0, 0, DateTimeKind.Utc), Score = 92m, RiskLevel = RiskLevel.Low },

                new DriverScoreHistory { Id = 8, DriverId = 4, Date = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), Score = 90m, RiskLevel = RiskLevel.Low },
                new DriverScoreHistory { Id = 9, DriverId = 4, Date = new DateTime(2026, 12, 18, 0, 0, 0, DateTimeKind.Utc), Score = 75m, RiskLevel = RiskLevel.Medium }
            ]);

        var awarded = await CreateService().EvaluateAndAwardBadgesAsync();

        var mostImproved = Assert.Single(awarded, b => b.BadgeName == BadgeNames.MostImproved);
        Assert.Equal(3, mostImproved.DriverId);
        Assert.Equal("2026-12", mostImproved.AwardPeriod);
    }

    [Fact]
    public async Task MostImproved_WhenNoPositiveImprovementOrSingleDayOnly_DoesNotAward()
    {
        var d1 = MakeDriver(1);
        var d2 = MakeDriver(2);
        _userRepo.Setup(r => r.GetUsersByRoleAsync(UserRoles.Driver)).ReturnsAsync([d1, d2]);

        _historyRepo.Setup(r => r.GetByDateRangeAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync([
                new DriverScoreHistory { Id = 1, DriverId = 1, Date = new DateTime(2026, 12, 5, 0, 0, 0, DateTimeKind.Utc), Score = 85m, RiskLevel = RiskLevel.Low },
                new DriverScoreHistory { Id = 2, DriverId = 1, Date = new DateTime(2026, 12, 18, 0, 0, 0, DateTimeKind.Utc), Score = 85m, RiskLevel = RiskLevel.Low },
                new DriverScoreHistory { Id = 3, DriverId = 2, Date = new DateTime(2026, 12, 18, 0, 0, 0, DateTimeKind.Utc), Score = 95m, RiskLevel = RiskLevel.Low }
            ]);

        var awarded = await CreateService().EvaluateAndAwardBadgesAsync();

        Assert.DoesNotContain(awarded, b => b.BadgeName == BadgeNames.MostImproved);
    }

    [Fact]
    public async Task DuplicatePrevention_AlreadyAwardedOrConcurrentDbConflict_SkipsInsertAndNotification()
    {
        var d1 = MakeDriver(10);
        var d2 = MakeDriver(20);
        _userRepo.Setup(r => r.GetUsersByRoleAsync(UserRoles.Driver)).ReturnsAsync([d1, d2]);
        SetupWeeklyTrips(10, MakeCompletedTrip(10, daysAgo: 1));
        SetupWeeklyTrips(20, MakeCompletedTrip(20, daysAgo: 1));

        // Driver 10 already has Smooth Driver for 2026-W51
        _driverBadgeRepo.Setup(r => r.ExistsAsync(10, 1, "2026-W51")).ReturnsAsync(true);
        // Driver 20 passes ExistsAsync but hits concurrent DB unique constraint on AddAsync
        _driverBadgeRepo.Setup(r => r.ExistsAsync(20, 1, "2026-W51")).ReturnsAsync(false);
        _driverBadgeRepo.Setup(r => r.AddAsync(It.Is<DriverBadge>(b => b.DriverId == 20)))
            .ThrowsAsync(new DbUpdateException("Unique constraint violation"));

        var awarded = await CreateService().EvaluateAndAwardBadgesAsync();

        Assert.Empty(awarded);
        _driverBadgeRepo.Verify(r => r.AddAsync(It.Is<DriverBadge>(b => b.DriverId == 10)), Times.Never);
        _notificationService.Verify(n => n.CreateAsync(
            It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>()), Times.Never);
    }

    [Fact]
    public async Task InactiveDrivers_AreExcludedFromAllBadgeEvaluations()
    {
        var deactivated = MakeDriver(10, isActive: false);
        var suspended = MakeDriver(11, isActive: true);
        suspended.Status = UserStatus.Deactive;
        _userRepo.Setup(r => r.GetUsersByRoleAsync(UserRoles.Driver)).ReturnsAsync([deactivated, suspended]);

        var awarded = await CreateService().EvaluateAndAwardBadgesAsync();

        Assert.Empty(awarded);
        _driverBadgeRepo.Verify(r => r.AddAsync(It.IsAny<DriverBadge>()), Times.Never);
    }

    [Fact]
    public async Task GetDriverBadgesAsync_EnforcesDriverSelfAccessAndTargetExistence()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.GetDriverBadgesAsync(targetDriverId: 8, requesterUserId: 7, requesterRole: UserRoles.Driver));

        _userRepo.Setup(r => r.GetUserByIdAsync(99)).ReturnsAsync((User?)null);
        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.GetDriverBadgesAsync(targetDriverId: 99, requesterUserId: 1, requesterRole: UserRoles.Admin));

        var driver = MakeDriver(7);
        _userRepo.Setup(r => r.GetUserByIdAsync(7)).ReturnsAsync(driver);
        _driverBadgeRepo.Setup(r => r.GetByDriverIdAsync(7)).ReturnsAsync([
            new DriverBadge
            {
                Id = 55,
                DriverId = 7,
                BadgeId = 1,
                AwardPeriod = "2026-W51",
                EarnedAt = FixedNow.UtcDateTime,
                Badge = _badges[0],
                Driver = driver
            }
        ]);

        var ownResult = await service.GetDriverBadgesAsync(7, 7, UserRoles.Driver);
        var managerResult = await service.GetDriverBadgesAsync(7, 2, UserRoles.SafetyManger);

        Assert.Single(ownResult);
        Assert.Single(managerResult);
        Assert.Equal(BadgeNames.SmoothDriver, ownResult[0].BadgeName);
    }

    private void SetupWeeklyTrips(int driverId, params Trip[] trips)
    {
        _tripRepo.Setup(r => r.GetCompletedTripsForDriverAsync(
                driverId, FixedNow.UtcDateTime.AddDays(-7), FixedNow.UtcDateTime))
            .ReturnsAsync(trips.ToList());
    }

    private void SetupWeeklyEvents(int driverId, params DrivingEvent[] events)
    {
        _eventRepo.Setup(r => r.GetByFilterAsync(
                FixedNow.UtcDateTime.AddDays(-7),
                FixedNow.UtcDateTime,
                driverId,
                null,
                false))
            .ReturnsAsync(events.ToList());
    }

    private static User MakeDriver(int id, int joinedDaysAgo = 90, bool isActive = true) => new()
    {
        Id = id,
        FullName = $"Driver {id}",
        Email = $"driver{id}@safedrive.test",
        IsActive = isActive,
        Status = isActive ? UserStatus.Active : UserStatus.Deactive,
        JoinedAt = FixedNow.UtcDateTime.Date.AddDays(-joinedDaysAgo),
        Role = new Role { Id = 3, Name = UserRoles.Driver }
    };

    private static Trip MakeCompletedTrip(int driverId, int daysAgo) => new()
    {
        Id = Random.Shared.Next(1, 10000),
        DriverId = driverId,
        Status = TripStatus.Completed,
        DistanceKm = 25m,
        Score = 96m,
        StartedAt = FixedNow.UtcDateTime.AddDays(-daysAgo).AddHours(-1),
        EndedAt = FixedNow.UtcDateTime.AddDays(-daysAgo)
    };

    private static DriverScoreHistory MakeHistory(int driverId, int daysAgo, decimal score) => new()
    {
        Id = Random.Shared.Next(1, 10000),
        DriverId = driverId,
        Date = DateTime.SpecifyKind(FixedNow.UtcDateTime.Date.AddDays(-daysAgo), DateTimeKind.Utc),
        Score = score,
        RiskLevel = score >= 80m ? RiskLevel.Low : score >= 60m ? RiskLevel.Medium : RiskLevel.High
    };
}
