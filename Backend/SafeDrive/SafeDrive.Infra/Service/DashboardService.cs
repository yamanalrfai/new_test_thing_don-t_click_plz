using SafeDrive.Core.DTOs.Dashboard;
using SafeDrive.Core.DTOs.Scoring;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using SafeDrive.Infra.Queries;

namespace SafeDrive.Infra.Service;

public class DashboardService(
    IScoreHistoryRepository scoreHistoryRepository,
    IDrivingEventRepository drivingEventRepository,
    TimeProvider? timeProvider = null,
    IDashboardKpiRepository? kpiRepository = null,
    IUserRepository? userRepository = null) : IDashboardService
{
    private DateTime UtcNow => (timeProvider ?? TimeProvider.System).GetUtcNow().UtcDateTime;

    public async Task<AdminDashboardDto> GetAdminDashboardAsync()
    {
        var kpis = await GetDashboardKpisAsync();
        var fleetHistory = await GetFleetScoreHistoryAsync();
        var eventsByType = await GetEventsByTypeAsync();

        return new AdminDashboardDto(
            kpis.ActiveDrivers,
            kpis.FleetAverageScore,
            kpis.HighRiskDrivers,
            kpis.EventsThisWeek,
            fleetHistory,
            eventsByType);
    }

    public async Task<DashboardKpisDto> GetDashboardKpisAsync()
    {
        var repo = kpiRepository ?? throw new InvalidOperationException(
            "Dashboard KPI repository is not configured.");

        var nowUtc = UtcNow;
        var fromUtc = nowUtc.AddDays(-30);
        var weekStartUtc = nowUtc.Date.AddDays(-(int)nowUtc.DayOfWeek);

        var activeDrivers = await repo.CountActiveDriversAsync(fromUtc, nowUtc);
        var fleetAverageScore = await repo.GetFleetAverageScoreAsync(fromUtc, nowUtc);
        var highRiskDrivers = await repo.CountHighRiskDriversAsync();
        var eventsThisWeek = await repo.CountEventsThisWeekAsync(weekStartUtc, nowUtc);

        return new DashboardKpisDto(
            activeDrivers,
            fleetAverageScore,
            highRiskDrivers,
            eventsThisWeek);
    }

    public async Task<SafetyManagerDashboardDto>
     GetSafetyManagerDashboardAsync()
    {
        var kpis = await GetDashboardKpisAsync();
        var fleetHistory = await GetFleetScoreHistoryAsync();
        var eventsByType = await GetEventsByTypeAsync();

        return new SafetyManagerDashboardDto(
            kpis.ActiveDrivers,
            kpis.FleetAverageScore,
            kpis.HighRiskDrivers,
            kpis.EventsThisWeek,
            fleetHistory,
            eventsByType);
    }

    // FR-27: a driver's own scorecard (current score, 8 weekly scores, events by type).
    public async Task<DriverScorecardDto> GetDriverScorecardAsync(int driverId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(driverId);

        var users = userRepository ?? throw new InvalidOperationException(
            "User repository is not configured.");

        var driver = await users.GetUserByIdAsync(driverId);
        if (driver is null ||
            !string.Equals(driver.Role?.Name, UserRoles.Driver, StringComparison.OrdinalIgnoreCase))
            throw new NotFoundException($"Driver {driverId} was not found.");

        var (fromUtc, toUtc) = DriverWeeklyScoreHistoryQuery.ResolveDateRange(
            UtcNow,
            DriverWeeklyScoreHistoryQuery.DefaultWeeks);

        // Days without completed trips are stored with score 0 and risk level NoData.
        // They are left out so they do not pull the weekly averages down.
        var histories = (await scoreHistoryRepository.GetByDriverIdAsync(driverId, fromUtc, toUtc))
            .Where(h => h.RiskLevel != SafeDrive.Core.Enums.RiskLevel.NoData);

        var weeklyScores = DriverWeeklyScoreHistoryQuery.AggregateDriverWeeklyHistory(
            histories,
            fromUtc,
            toUtc,
            driverId);

        var eventsByType = await GetDriverEventsByTypeAsync(driverId);

        return new DriverScorecardDto(
            driver.Id,
            driver.FullName,
            driver.CurrentScore,
            driver.RiskLevel,
            weeklyScores,
            eventsByType);
    }

    public Task<List<FleetScoreHistoryDto>> GetFleetScoreHistoryAsync()
    {
        return GetFleetScoreHistoryAsync(new FleetScoreHistoryFilterDto());
    }

    public async Task<List<FleetScoreHistoryDto>> GetFleetScoreHistoryAsync(
        FleetScoreHistoryFilterDto filter)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var (fromUtc, toUtc) = DriverWeeklyScoreHistoryQuery.ResolveDateRange(
            UtcNow,
            filter.Weeks,
            filter.FromDate,
            filter.ToDate);

        var histories = await scoreHistoryRepository.GetByDateRangeAsync(fromUtc, toUtc);

        return DriverWeeklyScoreHistoryQuery.AggregateFleetWeeklyHistory(
            histories,
            fromUtc,
            toUtc);
    }

    public async Task<List<DriverScoreHistoryDto>> GetDriverWeeklyScoreHistoryAsync(
        int driverId,
        DriverWeeklyHistoryFilterDto? filter = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(driverId);

        var effectiveFilter = filter ?? new DriverWeeklyHistoryFilterDto();

        var (fromUtc, toUtc) = DriverWeeklyScoreHistoryQuery.ResolveDateRange(
            UtcNow,
            effectiveFilter.Weeks,
            effectiveFilter.FromDate,
            effectiveFilter.ToDate);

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

    public Task<List<DriverScoreHistoryDto>> GetDriverWeeklyScoreHistoryAsync(
        int driverId,
        int currentUserId,
        string currentUserRole,
        DriverWeeklyHistoryFilterDto? filter = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(driverId);

        if (!IsManagerRole(currentUserRole) && currentUserId != driverId)
            throw new ForbiddenException("You can only view your own weekly score history.");

        return GetDriverWeeklyScoreHistoryAsync(driverId, filter);
    }

    public Task<List<EventsByTypeDto>> GetEventsByTypeAsync()
    {
        return GetEventsByTypeAsync(new EventsByTypeFilterDto());
    }

    public async Task<List<EventsByTypeDto>> GetEventsByTypeAsync(
        EventsByTypeFilterDto filter)
    {
        ArgumentNullException.ThrowIfNull(filter);

        if (filter.DriverId.HasValue)
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(filter.DriverId.Value);

        var (fromUtc, toUtc) = EventsByTypeQuery.ResolveDateRange(
            UtcNow,
            filter.Days,
            filter.FromDate,
            filter.ToDate);

        var events = await drivingEventRepository.GetByFilterAsync(
            fromUtc,
            toUtc,
            filter.DriverId,
            filter.Severity,
            filter.IncludeDismissed);

        return EventsByTypeQuery.Aggregate(
            events,
            fromUtc,
            toUtc,
            filter.DriverId,
            filter.Severity,
            filter.IncludeDismissed);
    }

    public Task<List<EventsByTypeDto>> GetDriverEventsByTypeAsync(
        int driverId,
        int days = EventsByTypeQuery.DefaultDays)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(driverId);

        return GetEventsByTypeAsync(new EventsByTypeFilterDto(
            Days: days,
            DriverId: driverId));
    }

    private static bool IsManagerRole(string? role) =>
        string.Equals(role, UserRoles.Admin, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(role, UserRoles.SafetyManger, StringComparison.OrdinalIgnoreCase);
}
