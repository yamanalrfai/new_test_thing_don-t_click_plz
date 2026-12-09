using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeDrive.Core.Service;

namespace SafeDrive.API.Controllers
{
    [ApiController]
    [Route("api/dashboard")]
    [Authorize]
    public class DashboardController(IDashboardService _dashboardService) : ControllerBase
    {
        // FR-25: Admin KPIs
        [HttpGet("admin/kpis")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAdminDashboardKpis()
        {
            var result =
                await _dashboardService.GetDashboardKpisAsync();

            return Ok(result);
        }

        // FR-25: Safety Manager KPIs
        [HttpGet("safety-manager/kpis")]
        [Authorize(Roles = "SafetyManager")]
        public async Task<IActionResult> GetSafetyManagerDashboardKpis()
        {
            var result =
                await _dashboardService.GetDashboardKpisAsync();

            return Ok(result);
        }


        [HttpGet("admin")]
        [Authorize(Roles = "Admin")]
        public Task<IActionResult> GetAdminDashboard()
        => throw new NotImplementedException();

        [HttpGet("safety-manager")]
        [Authorize(Roles = "SafetyManager")]
        public Task<IActionResult> GetSafetyManagerDashboard()
            => throw new NotImplementedException();

        [HttpGet("driver")]
        [Authorize(Roles = "Driver")]
        public Task<IActionResult> GetDriverDashboard()
            => throw new NotImplementedException();

        [HttpGet("fleet-score-history")]
        [Authorize(Roles = "SafetyManager,Admin")]
        public Task<IActionResult> GetFleetScoreHistory()
            => throw new NotImplementedException();

        [HttpGet("events-by-type")]
        [Authorize(Roles = "SafetyManager,Admin")]
        public Task<IActionResult> GetEventsByType()
            => throw new NotImplementedException();
    }
}
