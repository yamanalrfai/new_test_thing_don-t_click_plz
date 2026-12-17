using Moq;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Repository;
using SafeDrive.Infra.Service;
using UserEntity = SafeDrive.Core.Entities.User.User;
using RoleEntity = SafeDrive.Core.Entities.User.Role;

namespace SafeDrive.Tests.Scorecards;

// FR-27: DashboardService.GetDriverScorecardAsync
public class DriverScorecardServiceTests
{
    private static readonly DateTime FixedUtcNow = new(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc); // Wednesday
    private static readonly DateTime ExpectedFrom = new(2026, 10, 18, 0, 0, 0, DateTimeKind.Utc); // start of the 8th week
    private static readonly DateTime ExpectedTo = new(2026, 12, 9, 0, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IScoreHistoryRepository> _scoreHistoryRepo = new();
    private readonly Mock<IDrivingEventRepository> _drivingEventRepo = new();
    private readonly Mock<IUserRepository> _userRepo = new();

    private DashboardService CreateService() => new(
        _scoreHistoryRepo.Object,
        _drivingEventRepo.Object,
        new FixedTimeProvider(FixedUtcNow),
        userRepository: _userRepo.Object);

    private static UserEntity MakeUser(
        int id,
        string role = "Driver",
        decimal? score = 82.5m,
        RiskLevel risk = RiskLevel.Low) => new()
    {
        Id = id,
        FullName = "Sara Haddad",
        Email = "sara@example.com",
        Role = new RoleEntity { Name = role },
        CurrentScore = score,
        RiskLevel = risk
    };

    [Fact]
    public async Task GetDriverScorecardAsync_ReturnsScoreRiskWeeklyHistoryAndEvents()
    {
        _userRepo.Setup(r => r.GetUserByIdAsync(7)).ReturnsAsync(MakeUser(7));

        _scoreHistoryRepo
            .Setup(r => r.GetByDriverIdAsync(7, ExpectedFrom, ExpectedTo))
            .ReturnsAsync(
            [
                new DriverScoreHistory { DriverId = 7, Date = new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc), Score = 80m, RiskLevel = RiskLevel.Low },
                new DriverScoreHistory { DriverId = 7, Date = new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc), Score = 90m, RiskLevel = RiskLevel.Low },
                new DriverScoreHistory { DriverId = 7, Date = new DateTime(2026, 12, 8, 0, 0, 0, DateTimeKind.Utc), Score = 70m, RiskLevel = RiskLevel.Medium }
            ]);

        _drivingEventRepo
            .Setup(r => r.GetByFilterAsync(FixedUtcNow.AddDays(-30), FixedUtcNow, 7, null, false))
            .ReturnsAsync(
            [
                Event(EventType.Speeding, daysAgo: 1),
                Event(EventType.Speeding, daysAgo: 2),
                Event(EventType.HarshBraking, daysAgo: 3)
            ]);

        var result = await CreateService().GetDriverScorecardAsync(7);

        Assert.Equal(7, result.DriverId);
        Assert.Equal("Sara Haddad", result.DriverName);
        Assert.Equal(82.5m, result.CurrentScore);
        Assert.Equal(RiskLevel.Low, result.RiskLevel);

        Assert.Equal(2, result.WeeklyScores.Count);
        Assert.Equal(new DateTime(2026, 11, 29, 0, 0, 0, DateTimeKind.Utc), result.WeeklyScores[0].Date);
        Assert.Equal(85m, result.WeeklyScores[0].Score);
        Assert.Equal(new DateTime(2026, 12, 6, 0, 0, 0, DateTimeKind.Utc), result.WeeklyScores[1].Date);
        Assert.Equal(70m, result.WeeklyScores[1].Score);
        Assert.Equal(RiskLevel.Medium, result.WeeklyScores[1].RiskLevel);

        Assert.Equal(5, result.EventsByType.Count);
        Assert.Equal(2, result.EventsByType.Single(e => e.EventType == EventType.Speeding).Count);
        Assert.Equal(1, result.EventsByType.Single(e => e.EventType == EventType.HarshBraking).Count);
        Assert.Equal(0, result.EventsByType.Single(e => e.EventType == EventType.PhoneUse).Count);
    }

    [Fact]
    public async Task GetDriverScorecardAsync_IgnoresNoDataDaysSoTheyDoNotLowerTheWeeklyAverage()
    {
        _userRepo.Setup(r => r.GetUserByIdAsync(7)).ReturnsAsync(MakeUser(7));

        // The nightly job saves a day without trips as score 0 / NoData.
        _scoreHistoryRepo
            .Setup(r => r.GetByDriverIdAsync(7, ExpectedFrom, ExpectedTo))
            .ReturnsAsync(
            [
                new DriverScoreHistory { DriverId = 7, Date = new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc), Score = 0m, RiskLevel = RiskLevel.NoData },
                new DriverScoreHistory { DriverId = 7, Date = new DateTime(2026, 12, 8, 0, 0, 0, DateTimeKind.Utc), Score = 70m, RiskLevel = RiskLevel.Medium }
            ]);
        _drivingEventRepo
            .Setup(r => r.GetByFilterAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), 7, null, false))
            .ReturnsAsync([]);

        var result = await CreateService().GetDriverScorecardAsync(7);

        var week = Assert.Single(result.WeeklyScores);
        Assert.Equal(70m, week.Score);
    }

    [Fact]
    public async Task GetDriverScorecardAsync_DriverWithNoData_ReturnsNoDataAndEmptyHistory()
    {
        _userRepo.Setup(r => r.GetUserByIdAsync(7))
            .ReturnsAsync(MakeUser(7, score: null, risk: RiskLevel.NoData));
        _scoreHistoryRepo
            .Setup(r => r.GetByDriverIdAsync(7, ExpectedFrom, ExpectedTo))
            .ReturnsAsync([]);
        _drivingEventRepo
            .Setup(r => r.GetByFilterAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), 7, null, false))
            .ReturnsAsync([]);

        var result = await CreateService().GetDriverScorecardAsync(7);

        Assert.Null(result.CurrentScore);
        Assert.Equal(RiskLevel.NoData, result.RiskLevel);
        Assert.Empty(result.WeeklyScores);
        Assert.Equal(5, result.EventsByType.Count);
        Assert.All(result.EventsByType, e => Assert.Equal(0, e.Count));
    }

    [Fact]
    public async Task GetDriverScorecardAsync_UserIsNotADriver_ThrowsNotFound()
    {
        _userRepo.Setup(r => r.GetUserByIdAsync(3)).ReturnsAsync(MakeUser(3, role: "Admin"));

        await Assert.ThrowsAsync<NotFoundException>(() => CreateService().GetDriverScorecardAsync(3));

        _scoreHistoryRepo.Verify(
            r => r.GetByDriverIdAsync(It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()),
            Times.Never);
    }

    [Fact]
    public async Task GetDriverScorecardAsync_UnknownUser_ThrowsNotFound()
    {
        _userRepo.Setup(r => r.GetUserByIdAsync(99)).ReturnsAsync((UserEntity?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => CreateService().GetDriverScorecardAsync(99));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task GetDriverScorecardAsync_NonPositiveId_ThrowsArgumentOutOfRange(int driverId)
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => CreateService().GetDriverScorecardAsync(driverId));
    }

    [Fact]
    public async Task GetDriverScorecardAsync_WithoutUserRepository_ThrowsInvalidOperation()
    {
        var service = new DashboardService(
            _scoreHistoryRepo.Object,
            _drivingEventRepo.Object,
            new FixedTimeProvider(FixedUtcNow));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.GetDriverScorecardAsync(7));
    }

    private static DrivingEvent Event(EventType type, int daysAgo) => new()
    {
        Type = type,
        OccurredAt = FixedUtcNow.AddDays(-daysAgo),
        ReviewStatus = EventReviewStatus.New,
        Trip = new Trip { Id = 1, DriverId = 7 }
    };

    private sealed class FixedTimeProvider(DateTime utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(utcNow, TimeSpan.Zero);
    }
}
