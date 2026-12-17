using SafeDrive.Core.DTOs.Scoring;

namespace SafeDrive.Core.Service;

public interface IDriverLeaderboardService
{
    Task<IReadOnlyList<DriverLeaderboardEntryDto>> GetTopDriversAsync();

    Task<DriverLeaderboardEntryDto?> GetDriverRankingAsync(int driverId);
}
