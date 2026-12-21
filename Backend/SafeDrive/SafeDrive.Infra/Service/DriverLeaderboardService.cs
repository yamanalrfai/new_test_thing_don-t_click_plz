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
        var today = DateTime.SpecifyKind(
            timeProvider.GetUtcNow().UtcDateTime.Date,
            DateTimeKind.Utc);
        var from = today.AddDays(-(LookbackDays - 1));


        var drivers = (await userRepository.GetUsersByRoleAsync(
            UserRoles.Driver))
        .Where(d => d.IsActive)
        .ToList();

        var histories = await scoreHistoryRepository
        .GetByDateRangeAsync(from, today);

        var scoringDays = histories
          .Where(h => h.RiskLevel != RiskLevel.NoData)
          .GroupBy(h => h.DriverId)
          .ToDictionary(g => g.Key, g => g.Select(h => h.Date).Distinct().Count());

        var ranked = drivers
            .Where(d =>
                d.CurrentScore.HasValue &&
                d.RiskLevel != RiskLevel.NoData)
            .OrderByDescending(d => d.CurrentScore!.Value)
            .ThenBy(d => d.Id)
            .Select((d, index) => new DriverLeaderboardEntryDto(
                Rank: index + 1,
                DriverId: d.Id,
                DriverName: d.FullName,
                AverageScore: d.CurrentScore,
                ScoringDays: scoringDays.GetValueOrDefault(d.Id),
                HasSufficientData: true))
            .ToList();

        return new LeaderboardSnapshot(drivers, ranked);
    }

    private sealed record LeaderboardSnapshot(
        List<User> Drivers,
        List<DriverLeaderboardEntryDto> RankedDrivers);
}
