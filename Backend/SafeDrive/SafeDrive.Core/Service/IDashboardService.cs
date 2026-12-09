using SafeDrive.Core.DTOs.Dashboard;

namespace SafeDrive.Core.Service
{
    public interface IDashboardService
    {
        Task<DashboardKpisDto> GetDashboardKpisAsync();

        Task<AdminDashboardDto> GetAdminDashboardAsync();

        Task<SafetyManagerDashboardDto> GetSafetyManagerDashboardAsync();

        Task<DriverScorecardDto> GetDriverScorecardAsync(
            int driverId);

        Task<List<FleetScoreHistoryDto>>
            GetFleetScoreHistoryAsync();

        Task<List<EventsByTypeDto>>
            GetEventsByTypeAsync();
    }
}
