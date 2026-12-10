
using Moq;
using Xunit;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Repository;
using SafeDrive.Infra.Service;

namespace SafeDrive.Tests.Services;

public class WeeklyScorecardServiceTests
{
    private readonly Mock<IWeeklyScorecardRepository> _repo = new();

    private readonly WeeklyScorecardService _service;

    private readonly DateTime _fromUtc =
        new(2026, 12, 5, 21, 0, 0, DateTimeKind.Utc);

    private readonly DateTime _toUtc =
        new(2026, 12, 12, 21, 0, 0, DateTimeKind.Utc);

    public WeeklyScorecardServiceTests()
    {
        _service = new WeeklyScorecardService(_repo.Object);
    }

    private void SetupData(
        List<User> drivers,
        List<DrivingEvent> events)
    {
        _repo.Setup(r => r.GetActiveDriversAsync())
            .ReturnsAsync(drivers);

        _repo.Setup(r => r.GetWeeklyEventsAsync(
                _fromUtc, _toUtc))
            .ReturnsAsync(events);
    }

    [Fact]
    public async Task GetWeeklyScorecardsAsync_WithNoEvents_ReturnsEmptyEventList()
    {
        var driver = new User
        {
            Id = 1,
            FullName = "Ahmad",
            Email = "ahmad@example.com",
            CurrentScore = 90m,
            RiskLevel = RiskLevel.Low
        };

        SetupData(new List<User> { driver },
                  new List<DrivingEvent>());

        var result = await _service.GetWeeklyScorecardsAsync(
            _fromUtc, _toUtc);

        var scorecard = Assert.Single(result);

        Assert.Equal(1, scorecard.DriverId);
        Assert.Equal(90m, scorecard.CurrentScore);
        Assert.Empty(scorecard.TopEventTypes);
    }

    [Fact]
    public async Task GetWeeklyScorecardsAsync_ReturnsAllEventTypes()
    {
        var driver = new User
        {
            Id = 1,
            FullName = "Ahmad",
            Email = "ahmad@example.com",
            RiskLevel = RiskLevel.Medium
        };

        var trip = new Trip
        {
            Id = 10,
            DriverId = 1
        };

        var events = new List<DrivingEvent>
        {
            new() { Trip = trip, Type = EventType.Speeding },
            new() { Trip = trip, Type = EventType.Speeding },
            new() { Trip = trip, Type = EventType.PhoneUse },
            new() { Trip = trip, Type = EventType.HarshBraking },
            new() { Trip = trip, Type = EventType.SharpTurn },
            new() { Trip = trip, Type = EventType.HarshAcceleration }
        };

        SetupData(new List<User> { driver }, events);

        var result = await _service.GetWeeklyScorecardsAsync(
            _fromUtc, _toUtc);

        var scorecard = Assert.Single(result);

        Assert.Equal(5, scorecard.TopEventTypes.Count);

        Assert.Equal(
            EventType.Speeding,
            scorecard.TopEventTypes[0].EventType);

        Assert.Equal(2, scorecard.TopEventTypes[0].Count);

        Assert.Equal(
            6,
            scorecard.TopEventTypes.Sum(e => e.Count));
    }

    [Fact]
    public async Task GetWeeklyScorecardsAsync_WithNoDataScore_PreservesNoData()
    {
        var driver = new User
        {
            Id = 2,
            FullName = "Sara",
            Email = "sara@example.com",
            CurrentScore = null,
            RiskLevel = RiskLevel.NoData
        };

        SetupData(new List<User> { driver },
                  new List<DrivingEvent>());

        var result = await _service.GetWeeklyScorecardsAsync(
            _fromUtc, _toUtc);

        var scorecard = Assert.Single(result);

        Assert.Null(scorecard.CurrentScore);
        Assert.Equal(RiskLevel.NoData, scorecard.RiskLevel);
    }

    [Fact]
    public async Task GetWeeklyScorecardsAsync_WithInvalidDates_ThrowsException()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => _service.GetWeeklyScorecardsAsync(
                _toUtc,
                _fromUtc));
    }
}
