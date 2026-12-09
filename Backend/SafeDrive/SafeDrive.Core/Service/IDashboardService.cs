using SafeDrive.Core.DTOs.Dashboard;
using SafeDrive.Core.DTOs.Scoring;

namespace SafeDrive.Core.Service
{
    public interface IDashboardService
    {
        Task<AdminDashboardDto> GetAdminDashboardAsync();

        Task<SafetyManagerDashboardDto> GetSafetyManagerDashboardAsync();

        Task<DriverScorecardDto> GetDriverScorecardAsync(
            int driverId);

        Task<List<FleetScoreHistoryDto>> GetFleetScoreHistoryAsync();

        Task<List<EventsByTypeDto>> GetEventsByTypeAsync();

        Task<List<DriverScoreHistoryDto>> GetDriverWeeklyScoreHistoryAsync(
            int driverId,
            int weeks = 8);

        Task<List<EventsByTypeDto>> GetDriverEventsByTypeAsync(
            int driverId,
            int days = 30);
    }
}
