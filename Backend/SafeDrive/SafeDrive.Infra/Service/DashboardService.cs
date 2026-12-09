using SafeDrive.Core.DTOs.Dashboard;
using SafeDrive.Core.DTOs.Scoring;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using SafeDrive.Infra.Queries;

namespace SafeDrive.Infra.Service;

public class DashboardService(
    IScoreHistoryRepository scoreHistoryRepository,
    IDrivingEventRepository drivingEventRepository,
    TimeProvider? timeProvider = null) : IDashboardService
{
    private const int DefaultEventDays = 30;

    private DateTime UtcNow => (timeProvider ?? TimeProvider.System).GetUtcNow().UtcDateTime;

    public Task<AdminDashboardDto> GetAdminDashboardAsync()
    {
        throw new NotImplementedException();
    }

    public Task<SafetyManagerDashboardDto> GetSafetyManagerDashboardAsync()
    {
        throw new NotImplementedException();
    }

    public Task<DriverScorecardDto> GetDriverScorecardAsync(int driverId)
    {
        throw new NotImplementedException();
    }

    public async Task<List<FleetScoreHistoryDto>> GetFleetScoreHistoryAsync()
    {
        var (fromUtc, toUtc) = DriverWeeklyScoreHistoryQuery.ResolveDateRange(UtcNow);

        var histories = await scoreHistoryRepository.GetByDateRangeAsync(fromUtc, toUtc);

        return DriverWeeklyScoreHistoryQuery.AggregateFleetWeeklyHistory(
            histories,
            fromUtc,
            toUtc);
    }

    public async Task<List<DriverScoreHistoryDto>> GetDriverWeeklyScoreHistoryAsync(
        int driverId,
        int weeks = DriverWeeklyScoreHistoryQuery.DefaultWeeks)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(driverId);

        var (fromUtc, toUtc) = DriverWeeklyScoreHistoryQuery.ResolveDateRange(UtcNow, weeks);

        var histories = await scoreHistoryRepository.GetByDriverIdAsync(
            driverId,
            fromUtc,
            toUtc);

        return DriverWeeklyScoreHistoryQuery.AggregateDriverWeeklyHistory(
            histories,
            fromUtc,
            toUtc,
            driverId);
    }

    public async Task<List<EventsByTypeDto>> GetEventsByTypeAsync()
    {
        var toUtc = ToUtc(UtcNow);
        var fromUtc = toUtc.AddDays(-DefaultEventDays);

        var events = await drivingEventRepository.GetByDateRangeAsync(fromUtc, toUtc);

        var countsByType = events
            .Where(e =>
                e.ReviewStatus != EventReviewStatus.Dismissed &&
                ToUtc(e.OccurredAt) >= fromUtc &&
                ToUtc(e.OccurredAt) <= toUtc)
            .GroupBy(e => e.Type)
            .ToDictionary(g => g.Key, g => g.Count());

        return Enum.GetValues<EventType>()
            .Select(type => new EventsByTypeDto(type, countsByType.GetValueOrDefault(type, 0)))
            .OrderByDescending(dto => dto.Count)
            .ThenBy(dto => dto.EventType)
            .ToList();
    }

    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
