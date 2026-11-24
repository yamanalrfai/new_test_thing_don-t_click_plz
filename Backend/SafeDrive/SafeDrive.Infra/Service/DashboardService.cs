using SafeDrive.Core.DTOs.Dashboard;
using SafeDrive.Core.Service;

namespace SafeDrive.Infra.Service
{
    public class DashboardService : IDashboardService
    {
        public Task<AdminDashboardDto> GetAdminDashboardAsync()
        {
            throw new NotImplementedException();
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
