
using System.Security.Claims;
using Hangfire;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeDrive.Core.DTOs.Scoring;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using SafeDrive.Infra.Jobs;

namespace SafeDrive.API.Controllers;

[ApiController]
[Route("api/scores")]
[Authorize]
public class ScoresController(
    IDriverLeaderboardService leaderboardService) : ControllerBase
{
    [HttpGet("leaderboard")]
    [Authorize(Roles = UserRoles.Admin + "," +
                       UserRoles.SafetyManger + "," + UserRoles.Driver)]
    public async Task<IActionResult> GetLeaderboard()
        => Ok(await leaderboardService.GetTopDriversAsync());

    [HttpGet("my-ranking")]
    [Authorize(Roles = UserRoles.Driver)]
    public async Task<IActionResult> GetMyRanking()
    {
        var ranking = await leaderboardService
            .GetDriverRankingAsync(GetCurrentUserId());

        return ranking is null ? NotFound() : Ok(ranking);
    }

    [HttpGet("my-score")]
    [Authorize(Roles = UserRoles.Driver)]
    public async Task<IActionResult> GetMyScore(
        [FromServices] IUserRepository userRepository,
        [FromServices] ITripRepository tripRepository)
    {
        var result = await BuildDriverScoreAsync(
            GetCurrentUserId(), userRepository, tripRepository);

        return Ok(result);
    }

    [HttpGet("my-history")]
    [Authorize(Roles = UserRoles.Driver)]
    public async Task<IActionResult> GetMyHistory(
        [FromServices] IScoreHistoryRepository repository)
    {
        return Ok(await GetHistoryAsync(
            GetCurrentUserId(), repository));
    }

    [HttpGet("drivers/{driverId:int}")]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.SafetyManger)]
    public async Task<IActionResult> GetDriverScore(
        int driverId,
        [FromServices] IUserRepository userRepository,
        [FromServices] ITripRepository tripRepository)
    {
        var result = await BuildDriverScoreAsync(
            driverId, userRepository, tripRepository);

        return Ok(result);
    }

    [HttpGet("drivers/{driverId:int}/history")]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.SafetyManger)]
    public async Task<IActionResult> GetDriverHistory(
        int driverId,
        [FromServices] IScoreHistoryRepository repository)
    {
        return Ok(await GetHistoryAsync(driverId, repository));
    }

    [HttpPost("recalculate/{driverId:int}")]
    [Authorize(Roles = UserRoles.Admin)]
    public async Task<IActionResult> RecalculateDriver(
        int driverId,
        [FromServices] IScoringService scoringService,
        [FromServices] IUserRepository userRepository)
    {
        await EnsureDriverExistsAsync(driverId, userRepository);
        await scoringService.RecalculateDriverAsync(driverId);
        return NoContent();
    }

    [HttpPost("recalculate-all")]
    [Authorize(Roles = UserRoles.Admin)]
    public IActionResult RecalculateAll(
        [FromServices] IBackgroundJobClient jobs)
    {
        var jobId = jobs.Enqueue<NightlyScoreRecalculationJob>(
            job => job.ExecuteAsync());

        return Accepted(new
        {
            JobId = jobId,
            Message = "Score recalculation queued."
        });
    }

    private static async Task<DriverScoreResponseDto>
        BuildDriverScoreAsync(
            int driverId,
            IUserRepository users,
            ITripRepository trips)
    {
        var driver = await EnsureDriverExistsAsync(driverId, users);
        var now = DateTime.UtcNow;

        var recentTrips = await trips.GetCompletedTripsForDriverAsync(
            driverId, now.AddDays(-30), now);

        return new DriverScoreResponseDto(
            driver.Id,
            driver.FullName,
            driver.CurrentScore,
            driver.RiskLevel,
            recentTrips.Count,
            (double)recentTrips.Sum(t => t.DistanceKm));
    }

    private static async Task<User> EnsureDriverExistsAsync(
        int driverId, IUserRepository repository)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(driverId);

        var user = await repository.GetUserByIdAsync(driverId);

        if (user is null ||
            !string.Equals(
                user.Role?.Name,
                UserRoles.Driver,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new NotFoundException(
                $"Driver {driverId} was not found.");
        }

        return user;
    }

    private static async Task<List<DriverScoreHistoryDto>>
        GetHistoryAsync(int driverId, IScoreHistoryRepository repository)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(driverId);

        var now = DateTime.UtcNow;
        var histories = await repository.GetByDriverIdAsync(
            driverId, now.AddDays(-30), now);

        return histories
            .Select(h => new DriverScoreHistoryDto(
                h.Date, h.Score, h.RiskLevel))
            .ToList();
    }

    private int GetCurrentUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                 ?? User.FindFirst("sub")?.Value
                 ?? User.FindFirst("id")?.Value;

        if (int.TryParse(claim, out var id) && id > 0)
            return id;

        throw new UnauthorizedAccessException(
            "User identifier is missing or invalid in token.");
    }
}
