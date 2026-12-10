using Moq;
using SafeDrive.Core.DTOs.Dashboard;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Repository;
using SafeDrive.Infra.Service;

namespace SafeDrive.Tests.Dashboard;

public class DashboardServiceTests
{
    private static readonly DateTime FixedUtcNow = new(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc); // Wednesday

    private readonly Mock<IScoreHistoryRepository> _scoreHistoryRepo = new();
    private readonly Mock<IDrivingEventRepository> _drivingEventRepo = new();

    private DashboardService CreateService() => new(
        _scoreHistoryRepo.Object,
        _drivingEventRepo.Object,
        new FixedTimeProvider(FixedUtcNow));

    [Fact]
    public async Task GetFleetScoreHistoryAsync_Default_QueriesLast8WeeksAndAggregatesPerWeek()
    {
        var expectedFrom = new DateTime(2026, 10, 18, 0, 0, 0, DateTimeKind.Utc);
        var expectedTo = new DateTime(2026, 12, 9, 0, 0, 0, DateTimeKind.Utc);

        _scoreHistoryRepo
            .Setup(r => r.GetByDateRangeAsync(expectedFrom, expectedTo))
            .ReturnsAsync(
            [
                new DriverScoreHistory { DriverId = 1, Date = new DateTime(2026, 11, 29, 0, 0, 0, DateTimeKind.Utc), Score = 80m },
                new DriverScoreHistory { DriverId = 2, Date = new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc), Score = 90m },
                new DriverScoreHistory { DriverId = 1, Date = new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc), Score = 76m }
            ]);

        var result = await CreateService().GetFleetScoreHistoryAsync();

        Assert.Equal(2, result.Count);
        Assert.Equal(new DateTime(2026, 11, 29, 0, 0, 0, DateTimeKind.Utc), result[0].WeekStart);
        Assert.Equal(85m, result[0].AverageScore);
        Assert.Equal(new DateTime(2026, 12, 6, 0, 0, 0, DateTimeKind.Utc), result[1].WeekStart);
        Assert.Equal(76m, result[1].AverageScore);

        _scoreHistoryRepo.Verify(r => r.GetByDateRangeAsync(expectedFrom, expectedTo), Times.Once);
    }

    [Fact]
    public async Task GetEventsByTypeAsync_Default_QueriesLast30DaysExcludingDismissed()
    {
        var expectedFrom = FixedUtcNow.AddDays(-30);
        var expectedTo = FixedUtcNow;

        _drivingEventRepo
            .Setup(r => r.GetByFilterAsync(expectedFrom, expectedTo, null, null, false))
            .ReturnsAsync(
            [
                new DrivingEvent { Type = EventType.Speeding, OccurredAt = FixedUtcNow.AddDays(-1), ReviewStatus = EventReviewStatus.New },
                new DrivingEvent { Type = EventType.Speeding, OccurredAt = FixedUtcNow.AddDays(-4), ReviewStatus = EventReviewStatus.Accepted },
                new DrivingEvent { Type = EventType.PhoneUse, OccurredAt = FixedUtcNow.AddDays(-2), ReviewStatus = EventReviewStatus.Disputed }
            ]);

        var result = await CreateService().GetEventsByTypeAsync();

        Assert.Equal(5, result.Count);
        Assert.Equal(EventType.Speeding, result[0].EventType);
        Assert.Equal(2, result[0].Count);
        Assert.Equal(EventType.PhoneUse, result[1].EventType);
        Assert.Equal(1, result[1].Count);
        Assert.Equal(0, result.Single(x => x.EventType == EventType.HarshBraking).Count);

        _drivingEventRepo.Verify(
            r => r.GetByFilterAsync(expectedFrom, expectedTo, null, null, false),
            Times.Once);
    }

    [Fact]
    public async Task GetEventsByTypeAsync_WithFilters_ForwardsFiltersToRepository()
    {
        var from = new DateTime(2026, 11, 15, 0, 0, 0, DateTimeKind.Utc);
        var to = new DateTime(2026, 12, 5, 0, 0, 0, DateTimeKind.Utc);
        var filter = new EventsByTypeFilterDto(
            Days: 30,
            FromDate: from,
            ToDate: to,
            DriverId: 5,
            Severity: SeverityLevel.High,
            IncludeDismissed: true);

        _drivingEventRepo
            .Setup(r => r.GetByFilterAsync(from, to, 5, SeverityLevel.High, true))
            .ReturnsAsync(
            [
                new DrivingEvent
                {
                    Type = EventType.HarshBraking,
                    Severity = SeverityLevel.High,
                    OccurredAt = new DateTime(2026, 11, 20, 0, 0, 0, DateTimeKind.Utc),
                    ReviewStatus = EventReviewStatus.Dismissed,
                    Trip = new Trip { Id = 1, DriverId = 5 }
                }
            ]);

        var result = await CreateService().GetEventsByTypeAsync(filter);

        Assert.Equal(1, result.Single(x => x.EventType == EventType.HarshBraking).Count);
        _drivingEventRepo.Verify(
            r => r.GetByFilterAsync(from, to, 5, SeverityLevel.High, true),
            Times.Once);
    }

    [Fact]
    public async Task GetDriverWeeklyScoreHistoryAsync_ReturnsWeeklyAggregatesWithRiskLevels()
    {
        var expectedFrom = new DateTime(2026, 10, 18, 0, 0, 0, DateTimeKind.Utc);
        var expectedTo = new DateTime(2026, 12, 9, 0, 0, 0, DateTimeKind.Utc);

        _scoreHistoryRepo
            .Setup(r => r.GetByDriverIdAsync(7, expectedFrom, expectedTo))
            .ReturnsAsync(
            [
                new DriverScoreHistory { DriverId = 7, Date = new DateTime(2026, 12, 6, 0, 0, 0, DateTimeKind.Utc), Score = 84m },
                new DriverScoreHistory { DriverId = 7, Date = new DateTime(2026, 12, 8, 0, 0, 0, DateTimeKind.Utc), Score = 88m }
            ]);

        var result = await CreateService().GetDriverWeeklyScoreHistoryAsync(7);

        Assert.Single(result);
        Assert.Equal(new DateTime(2026, 12, 6, 0, 0, 0, DateTimeKind.Utc), result[0].Date);
        Assert.Equal(86m, result[0].Score);
        Assert.Equal(RiskLevel.Low, result[0].RiskLevel);
    }

    [Theory]
    [InlineData(UserRoles.Admin)]
    [InlineData(UserRoles.SafetyManger)]
    public async Task GetDriverWeeklyScoreHistoryAsync_ManagerRoles_CanAccessAnyDriver(string role)
    {
        _scoreHistoryRepo
            .Setup(r => r.GetByDriverIdAsync(12, It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync([]);

        var result = await CreateService().GetDriverWeeklyScoreHistoryAsync(
            driverId: 12,
            currentUserId: 1,
            currentUserRole: role);

        Assert.Empty(result);
        _scoreHistoryRepo.Verify(
            r => r.GetByDriverIdAsync(12, It.IsAny<DateTime>(), It.IsAny<DateTime>()),
            Times.Once);
    }

    [Fact]
    public async Task GetDriverWeeklyScoreHistoryAsync_DriverOwnId_Succeeds()
    {
        _scoreHistoryRepo
            .Setup(r => r.GetByDriverIdAsync(7, It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync([]);

        var result = await CreateService().GetDriverWeeklyScoreHistoryAsync(
            driverId: 7,
            currentUserId: 7,
            currentUserRole: UserRoles.Driver);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetDriverWeeklyScoreHistoryAsync_DriverOtherId_ThrowsForbidden()
    {
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            CreateService().GetDriverWeeklyScoreHistoryAsync(
                driverId: 7,
                currentUserId: 99,
                currentUserRole: UserRoles.Driver));

        _scoreHistoryRepo.Verify(
            r => r.GetByDriverIdAsync(It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()),
            Times.Never);
    }

    [Fact]
    public async Task GetDriverEventsByTypeAsync_ScopesToDriverAnd30Days()
    {
        var expectedFrom = FixedUtcNow.AddDays(-30);

        _drivingEventRepo
            .Setup(r => r.GetByFilterAsync(expectedFrom, FixedUtcNow, 4, null, false))
            .ReturnsAsync(
            [
                new DrivingEvent
                {
                    Type = EventType.SharpTurn,
                    OccurredAt = FixedUtcNow.AddDays(-3),
                    ReviewStatus = EventReviewStatus.New,
                    Trip = new Trip { Id = 1, DriverId = 4 }
                }
            ]);

        var result = await CreateService().GetDriverEventsByTypeAsync(4);

        Assert.Equal(1, result.Single(x => x.EventType == EventType.SharpTurn).Count);
        _drivingEventRepo.Verify(
            r => r.GetByFilterAsync(expectedFrom, FixedUtcNow, 4, null, false),
            Times.Once);
    }

    private sealed class FixedTimeProvider(DateTime utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(utcNow, TimeSpan.Zero);
    }
}
