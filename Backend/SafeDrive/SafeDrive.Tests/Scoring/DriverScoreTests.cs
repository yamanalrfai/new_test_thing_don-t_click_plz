using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using Moq;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Repository;
using SafeDrive.Infra.Service;

namespace SafeDrive.Tests.Scoring;

public class DriverScoreTests
{
    private readonly Mock<ITripRepository> _tripRepo = new();
    private readonly Mock<IDrivingEventRepository> _drivingEventsRepo = new();
    private readonly Mock<IUserRepository> _userRepo = new();
    private readonly Mock<IScoreHistoryRepository> _scoreHistoryRepo = new();

    private ScoringService CreateService(
        Trip[] trips,
        bool persistHistory = false)
    {
        _tripRepo.Setup(r => r.GetCompletedTripsForDriverAsync(
                It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync(trips.ToList());

        return new ScoringService(
     _tripRepo.Object,
     _drivingEventsRepo.Object,
      _userRepo.Object,
      persistHistory ? _scoreHistoryRepo.Object : null);
    }

    [Fact]
    public async Task CalculateDriverScore_DistanceWeighted_Returns6750()
    {
        var service = CreateService([
            CreateTrip(90m, 10m, 2),
            CreateTrip(60m, 30m, 1)]);

        var score = await service.CalculateDriverScoreAsync(7);

        // (90 * 10 + 60 * 30) / (10 + 30) = 67.50
        Assert.Equal(67.50m, score);
    }

    [Fact]
    public async Task CalculateDriverScore_OneTrip_ReturnsTripScore()
    {
        var service = CreateService([CreateTrip(82m, 12m, 1)]);

        Assert.Equal(82m, await service.CalculateDriverScoreAsync(7));
    }

    [Fact]
    public async Task CalculateDriverScore_NoTrips_ReturnsNoData()
    {
        var service = CreateService([]);

        Assert.Null(await service.CalculateDriverScoreAsync(7));
    }

    [Fact]
    public async Task CalculateDriverScore_ZeroDistance_ReturnsNoData()
    {
        var service = CreateService([CreateTrip(95m, 0m, 1)]);

        Assert.Null(await service.CalculateDriverScoreAsync(7));
    }

    [Fact]
    public async Task CalculateDriverScore_IgnoresZeroDistanceTrips()
    {
        var service = CreateService([
            CreateTrip(10m, 0m, 1),
            CreateTrip(80m, 20m, 1)]);

        Assert.Equal(80m, await service.CalculateDriverScoreAsync(7));
    }

    [Fact]
    public async Task CalculateDriverScore_ExcludesOldAndInProgressTrips()
    {
        var oldTrip = CreateTrip(10m, 100m, 31);
        var inProgress = CreateTrip(20m, 100m, 1);
        inProgress.Status = TripStatus.InProgress;
        inProgress.EndedAt = null;

        var service = CreateService([oldTrip, inProgress, CreateTrip(88m, 15m, 2)]);

        Assert.Equal(88m, await service.CalculateDriverScoreAsync(7));
    }

    [Fact]
    public async Task CalculateDriverScore_IgnoresFutureEndedTrips()
    {
        var futureTrip = CreateTrip(0m, 100m, -1);
        var service = CreateService([futureTrip, CreateTrip(95m, 10m, 1)]);

        Assert.Equal(95m, await service.CalculateDriverScoreAsync(7));
    }

    [Fact]
    public async Task CalculateDriverScore_RoundsHalfAwayFromZero()
    {
        var service = CreateService([
            CreateTrip(70.12m, 1m, 1),
            CreateTrip(70.13m, 1m, 1)]);

        Assert.Equal(70.13m, await service.CalculateDriverScoreAsync(7));
    }

    [Fact]
    public async Task CalculateDriverScore_PassesDriverAndThirtyDayUtcWindow()
    {
        var before = DateTime.UtcNow;
        var service = CreateService([]);

        await service.CalculateDriverScoreAsync(7);

        var after = DateTime.UtcNow;
        _tripRepo.Verify(r => r.GetCompletedTripsForDriverAsync(
                7,
                It.Is<DateTime>(from =>
                    from >= before.AddDays(-30) && from <= after.AddDays(-30)),
                It.Is<DateTime>(to =>
                    to >= before && to <= after)),
            Times.Once);
    }

    [Theory]
    [InlineData(80, RiskLevel.Low)]
    [InlineData(79.99, RiskLevel.Medium)]
    [InlineData(60, RiskLevel.Medium)]
    [InlineData(59.99, RiskLevel.High)]
    public async Task RecalculateDriver_AssignsRiskLevelAtBoundaries(
        decimal score,
        RiskLevel expectedRiskLevel)
    {
        var service = CreateService([CreateTrip(score, 10m, 1)]);

        await service.RecalculateDriverAsync(7);

        _userRepo.Verify(r => r.UpdateScoreAndRiskLevelAsync(
                7,
                score,
                expectedRiskLevel),
            Times.Once);
    }

    [Fact]
    public async Task RecalculateDriver_WithNoRecentTripsAssignsNoData()
    {
        var service = CreateService([]);

        await service.RecalculateDriverAsync(7);

        _userRepo.Verify(r => r.UpdateScoreAndRiskLevelAsync(
                7,
                null,
                RiskLevel.NoData),
            Times.Once);
    }

    [Fact]
    public async Task RecalculateDriver_PersistsOneUtcHistorySnapshotPerDay()
    {
        var service = CreateService([CreateTrip(82m, 12m, 1)], persistHistory: true);

        await service.RecalculateDriverAsync(7);

        _scoreHistoryRepo.Verify(r => r.GetByDriverAndDateAsync(
            7,
            It.Is<DateTime>(date => date.Kind == DateTimeKind.Utc && date == date.Date)),
            Times.Once);
        _scoreHistoryRepo.Verify(r => r.AddAsync(It.Is<DriverScoreHistory>(history =>
            history.DriverId == 7 &&
            history.Score == 82m &&
            history.RiskLevel == RiskLevel.Low &&
            history.Date.Kind == DateTimeKind.Utc)), Times.Once);
    }

    private static Trip CreateTrip(
        decimal score, decimal distance, int daysAgo) => new()
        {
            Id = daysAgo,
            DriverId = 7,
            Status = TripStatus.Completed,
            Score = score,
            DistanceKm = distance,
            StartedAt = DateTime.UtcNow.AddDays(-daysAgo).AddHours(-1),
            EndedAt = DateTime.UtcNow.AddDays(-daysAgo)
        };
}
