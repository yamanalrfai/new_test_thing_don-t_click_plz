using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SafeDrive.API.Controllers;
using SafeDrive.Core.DTOs.Scoring;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using SafeDrive.Infra.Service;

namespace SafeDrive.Tests.Scoring;

public class DriverLeaderboardTests
{
    private static readonly DateTimeOffset CurrentTime =
        new(2026, 12, 17, 16, 0, 0, TimeSpan.Zero);

    private readonly Mock<IScoreHistoryRepository> _historyRepository = new();
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<TimeProvider> _timeProvider = new();

    public DriverLeaderboardTests()
    {
        _timeProvider.Setup(provider => provider.GetUtcNow()).Returns(CurrentTime);
    }

    [Fact]
    public async Task GetTopDriversAsync_ReturnsTenByAverageScoreAndUsesLastThirtyUtcDates()
    {
        var drivers = Enumerable.Range(1, 12)
      .Select(id => new User
      {
          Id = id,
          FullName = $"Driver {id}",
          CurrentScore = 100m - id,
          RiskLevel = RiskLevel.Low
      })
      .ToList();
        var today = CurrentTime.UtcDateTime.Date;
        var histories = Enumerable.Range(1, 12)
            .Select(id => new DriverScoreHistory
            {
                DriverId = id,
                Date = DateTime.SpecifyKind(today, DateTimeKind.Utc),
                Score = 100m - id,
                RiskLevel = RiskLevel.Low
            })
            .ToList();
        histories.Add(new DriverScoreHistory
        {
            DriverId = 1,
            Date = DateTime.SpecifyKind(today.AddDays(-1), DateTimeKind.Utc),
            Score = 80m,
            RiskLevel = RiskLevel.Low
        });

        SetupData(drivers, histories);

        var result = await CreateService().GetTopDriversAsync();

        Assert.Equal(1, result[0].DriverId);
        Assert.Equal(2, result[1].DriverId);
        Assert.Equal(10, result[^1].DriverId);
        Assert.Equal(10, result[^1].Rank);
        Assert.Equal(90m, result[^1].AverageScore);
        Assert.Equal(1, result[^1].ScoringDays);
        Assert.All(result, entry => Assert.True(entry.HasSufficientData));
        _historyRepository.Verify(repository => repository.GetByDateRangeAsync(
            new DateTime(2026, 11, 18, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 17, 0, 0, 0, DateTimeKind.Utc)), Times.Once);
    }

    [Fact]
    public async Task GetDriverRankingAsync_WithInsufficientData_ReturnsUnrankedDriver()
    {
        var driver = new User { Id = 7, FullName = "New Driver" };
        var history = new DriverScoreHistory
        {
            DriverId = driver.Id,
            Date = DateTime.SpecifyKind(CurrentTime.UtcDateTime.Date, DateTimeKind.Utc),
            Score = 0m,
            RiskLevel = RiskLevel.NoData
        };
        SetupData(new List<User> { driver }, new List<DriverScoreHistory> { history });

        var result = await CreateService().GetDriverRankingAsync(driver.Id);

        Assert.NotNull(result);
        Assert.Null(result.Rank);
        Assert.Equal(driver.Id, result.DriverId);
        Assert.Equal(driver.FullName, result.DriverName);
        Assert.Null(result.AverageScore);
        Assert.Equal(0, result.ScoringDays);
        Assert.False(result.HasSufficientData);
    }

    [Fact]
    public async Task GetDriverRankingAsync_ReturnsRankingOutsideTopTen()
    {
        var drivers = Enumerable.Range(1, 12)
    .Select(id => new User
    {
        Id = id,
        FullName = $"Driver {id}",
        CurrentScore = 100m - id,
        RiskLevel = RiskLevel.Low
    })
    .ToList();
        var today = DateTime.SpecifyKind(CurrentTime.UtcDateTime.Date, DateTimeKind.Utc);
        var histories = Enumerable.Range(1, 12)
            .Select(id => new DriverScoreHistory
            {
                DriverId = id,
                Date = today,
                Score = 100m - id,
                RiskLevel = RiskLevel.Low
            })
            .ToList();
        SetupData(drivers, histories);

        var result = await CreateService().GetDriverRankingAsync(11);

        Assert.NotNull(result);
        Assert.Equal(11, result.Rank);
        Assert.Equal(89m, result.AverageScore);
        Assert.True(result.HasSufficientData);
    }

    [Fact]
    public async Task GetMyRanking_UsesAuthenticatedDriverIdAndIsDriverOnly()
    {
        var expected = new DriverLeaderboardEntryDto(
            4, 17, "Driver 17", 91m, 3, true);
        var service = new Mock<IDriverLeaderboardService>();
        service.Setup(x => x.GetDriverRankingAsync(17)).ReturnsAsync(expected);
        var controller = new ScoresController(service.Object);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    new[] { new Claim(ClaimTypes.NameIdentifier, "17") },
                    "TestAuth"))
            }
        };

        var action = await controller.GetMyRanking();

        var ok = Assert.IsType<OkObjectResult>(action);
        Assert.Same(expected, ok.Value);
        service.Verify(x => x.GetDriverRankingAsync(17), Times.Once);

        var method = typeof(ScoresController).GetMethod(nameof(ScoresController.GetMyRanking));
        Assert.NotNull(method);
        Assert.Equal("my-ranking", method!.GetCustomAttribute<HttpGetAttribute>()!.Template);
        Assert.Equal(UserRoles.Driver, method.GetCustomAttribute<AuthorizeAttribute>()!.Roles);
    }

    [Fact]
    public void LeaderboardEndpoint_AllowsOnlyAuthenticatedApplicationRoles()
    {
        var method = typeof(ScoresController).GetMethod(nameof(ScoresController.GetLeaderboard));
        Assert.NotNull(method);

        var authorize = method!.GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(authorize);
        Assert.Equal(
            new[] { UserRoles.Admin, UserRoles.SafetyManger, UserRoles.Driver },
            authorize!.Roles!.Split(','));
        Assert.Equal("leaderboard", method.GetCustomAttribute<HttpGetAttribute>()!.Template);
    }

    private void SetupData(List<User> drivers, List<DriverScoreHistory> histories)
    {
        _userRepository.Setup(repository => repository.GetUsersByRoleAsync(UserRoles.Driver))
            .ReturnsAsync(drivers);
        _historyRepository.Setup(repository => repository.GetByDateRangeAsync(
                It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync(histories);
    }

    private DriverLeaderboardService CreateService() =>
        new(_historyRepository.Object, _userRepository.Object, _timeProvider.Object);
}
