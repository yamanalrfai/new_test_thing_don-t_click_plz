using SafeDrive.Core.DTOs.Dashboard;
using SafeDrive.Core.DTOs.Scoring;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using SafeDrive.Infra.Queries;

namespace SafeDrive.Infra.Service;

public class DashboardService(
    IScoreHistoryRepository scoreHistoryRepository,
    IDrivingEventRepository drivingEventRepository,
    TimeProvider? timeProvider = null) : IDashboardService
{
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
        var (fromUtc, toUtc) = EventsByTypeQuery.ResolveDateRange(UtcNow);

        var events = await drivingEventRepository.GetByFilterAsync(
            fromUtc,
            toUtc,
            includeDismissed: false);

        return EventsByTypeQuery.Aggregate(events, fromUtc, toUtc);
    }

    public async Task<List<EventsByTypeDto>> GetDriverEventsByTypeAsync(
        int driverId,
        int days = EventsByTypeQuery.DefaultDays)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(driverId);

        var (fromUtc, toUtc) = EventsByTypeQuery.ResolveDateRange(UtcNow, days);

        var events = await drivingEventRepository.GetByFilterAsync(
            fromUtc,
            toUtc,
            driverId: driverId,
            includeDismissed: false);

        return EventsByTypeQuery.Aggregate(events, fromUtc, toUtc, driverId: driverId);
    }
}
