using SafeDrive.Core.DTOs.Scoring;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;

namespace SafeDrive.Infra.Service;

public sealed class DriverLeaderboardService(
    IScoreHistoryRepository scoreHistoryRepository,
    IUserRepository userRepository,
    TimeProvider timeProvider) : IDriverLeaderboardService
{
    private const int LookbackDays = 30;
    private const int TopDriverCount = 10;

    public async Task<IReadOnlyList<DriverLeaderboardEntryDto>> GetTopDriversAsync()
    {
        var snapshot = await BuildLeaderboardAsync();
        return snapshot.RankedDrivers.Take(TopDriverCount).ToArray();
    }

    public async Task<DriverLeaderboardEntryDto?> GetDriverRankingAsync(int driverId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(driverId);

        var snapshot = await BuildLeaderboardAsync();
        var driver = snapshot.Drivers.FirstOrDefault(x => x.Id == driverId);
        if (driver is null)
            return null;

        return snapshot.RankedDrivers.FirstOrDefault(x => x.DriverId == driverId)
            ?? new DriverLeaderboardEntryDto(
                Rank: null,
                DriverId: driver.Id,
                DriverName: driver.FullName,
                AverageScore: null,
                ScoringDays: 0,
                HasSufficientData: false);
    }

    private async Task<LeaderboardSnapshot> BuildLeaderboardAsync()
    {
        var todayUtc = DateTime.SpecifyKind(
            timeProvider.GetUtcNow().UtcDateTime.Date,
            DateTimeKind.Utc);
        var fromUtc = todayUtc.AddDays(-(LookbackDays - 1));

        var driversTask = userRepository.GetUsersByRoleAsync(UserRoles.Driver);
        var historiesTask = scoreHistoryRepository.GetByDateRangeAsync(fromUtc, todayUtc);
        await Task.WhenAll(driversTask, historiesTask);

        var drivers = await driversTask;
        var histories = await historiesTask;
        var activeDrivers = drivers
            .Where(driver => driver.IsActive)
            .ToList();
        var driverNames = activeDrivers.ToDictionary(driver => driver.Id, driver => driver.FullName);

        var rankedDrivers = histories
            .Where(history =>
                history.RiskLevel != RiskLevel.NoData &&
                driverNames.ContainsKey(history.DriverId))
            .GroupBy(history => history.DriverId)
            .Select(group => new
            {
                DriverId = group.Key,
                AverageScore = Math.Round(
                    group.Average(history => history.Score),
                    2,
                    MidpointRounding.AwayFromZero),
                ScoringDays = group.Count()
            })
            .OrderByDescending(driver => driver.AverageScore)
            .ThenBy(driver => driver.DriverId)
            .Select((driver, index) => new DriverLeaderboardEntryDto(
                Rank: index + 1,
                DriverId: driver.DriverId,
                DriverName: driverNames[driver.DriverId],
                AverageScore: driver.AverageScore,
                ScoringDays: driver.ScoringDays,
                HasSufficientData: true))
            .ToList();

        return new LeaderboardSnapshot(activeDrivers, rankedDrivers);
    }

    private sealed record LeaderboardSnapshot(
        List<User> Drivers,
        List<DriverLeaderboardEntryDto> RankedDrivers);
}
