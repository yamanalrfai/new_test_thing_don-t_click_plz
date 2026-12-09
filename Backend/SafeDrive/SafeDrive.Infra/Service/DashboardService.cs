using SafeDrive.Core.DTOs.Dashboard;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;

namespace SafeDrive.Infra.Service
{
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
    }
}
