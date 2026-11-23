using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SafeDrive.API.Controllers
{
    [ApiController]
    [Route("api/dashboard")]
    [Authorize]
    public class DashboardController : ControllerBase
    {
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
