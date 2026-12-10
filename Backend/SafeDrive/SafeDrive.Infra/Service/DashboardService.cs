<<<<<<< HEAD
﻿using SafeDrive.Core.DTOs.Dashboard;
=======
using SafeDrive.Core.DTOs.Dashboard;
using SafeDrive.Core.DTOs.Scoring;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Exceptions;
>>>>>>> origin/main
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using SafeDrive.Infra.Queries;

namespace SafeDrive.Infra.Service;

public class DashboardService(
    IScoreHistoryRepository scoreHistoryRepository,
    IDrivingEventRepository drivingEventRepository,
    TimeProvider? timeProvider = null) : IDashboardService
{
<<<<<<< HEAD
    public class DashboardService(IDashboardKpiRepository _kpiRepo) : IDashboardService
    {

        public Task<AdminDashboardDto> GetAdminDashboardAsync()
        {
            throw new NotImplementedException();
        }

        public async Task<DashboardKpisDto> GetDashboardKpisAsync()
        {
            var nowUtc = DateTime.UtcNow;

            // Last 30 days
            var fromUtc = nowUtc.AddDays(-30);

            // Sunday 00:00 UTC
            var weekStartUtc = nowUtc.Date
                .AddDays(-(int)nowUtc.DayOfWeek);

            var activeDrivers =
                await _kpiRepo.CountActiveDriversAsync(
                    fromUtc, nowUtc);

            var fleetAverageScore =
                await _kpiRepo.GetFleetAverageScoreAsync(
                    fromUtc, nowUtc);

            var highRiskDrivers =
                await _kpiRepo.CountHighRiskDriversAsync();

            var eventsThisWeek =
                await _kpiRepo.CountEventsThisWeekAsync(
                    weekStartUtc, nowUtc);

            return new DashboardKpisDto(
                activeDrivers,
                fleetAverageScore,
                highRiskDrivers,
                eventsThisWeek
            );
        }

        public Task<DriverScorecardDto> GetDriverScorecardAsync(int driverId)
        {
            throw new NotImplementedException();
        }

        public Task<List<EventsByTypeDto>> GetEventsByTypeAsync()
        {
            throw new NotImplementedException();
        }

        public Task<List<FleetScoreHistoryDto>> GetFleetScoreHistoryAsync()
        {
            throw new NotImplementedException();
        }

        public Task<SafetyManagerDashboardDto> GetSafetyManagerDashboardAsync()
        {
            throw new NotImplementedException();
        }
=======
    private DateTime UtcNow => (timeProvider ?? TimeProvider.System).GetUtcNow().UtcDateTime;

    public Task<AdminDashboardDto> GetAdminDashboardAsync()
    {
        throw new NotImplementedException();
>>>>>>> origin/main
    }

    public Task<SafetyManagerDashboardDto> GetSafetyManagerDashboardAsync()
    {
        throw new NotImplementedException();
    }

    public Task<DriverScorecardDto> GetDriverScorecardAsync(int driverId)
    {
        throw new NotImplementedException();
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
