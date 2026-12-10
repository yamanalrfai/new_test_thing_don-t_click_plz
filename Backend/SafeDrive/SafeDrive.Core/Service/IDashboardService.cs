using SafeDrive.Core.DTOs.Dashboard;
using SafeDrive.Core.DTOs.Scoring;

namespace SafeDrive.Core.Service
{
    public interface IDashboardService
    {
        Task<DashboardKpisDto> GetDashboardKpisAsync();

        Task<AdminDashboardDto> GetAdminDashboardAsync();

        Task<SafetyManagerDashboardDto> GetSafetyManagerDashboardAsync();

        Task<DriverScorecardDto> GetDriverScorecardAsync(
            int driverId);

        Task<List<FleetScoreHistoryDto>> GetFleetScoreHistoryAsync();

        Task<List<FleetScoreHistoryDto>> GetFleetScoreHistoryAsync(
            FleetScoreHistoryFilterDto filter);

        Task<List<EventsByTypeDto>> GetEventsByTypeAsync();

        Task<List<EventsByTypeDto>> GetEventsByTypeAsync(
            EventsByTypeFilterDto filter);

        Task<List<DriverScoreHistoryDto>> GetDriverWeeklyScoreHistoryAsync(
            int driverId,
            DriverWeeklyHistoryFilterDto? filter = null);

        Task<List<DriverScoreHistoryDto>> GetDriverWeeklyScoreHistoryAsync(
            int driverId,
            int currentUserId,
            string currentUserRole,
            DriverWeeklyHistoryFilterDto? filter = null);

        Task<List<EventsByTypeDto>> GetDriverEventsByTypeAsync(
            int driverId,
            int days = 30);
    }
}
