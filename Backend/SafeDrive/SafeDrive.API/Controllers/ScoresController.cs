using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SafeDrive.API.Controllers
{
    [ApiController]
    [Route("api/scores")]
    [Authorize]
    public class ScoresController : ControllerBase
    {
        [HttpGet("my-score")]
        [Authorize(Roles = "Driver")]
        public Task<IActionResult> GetMyScore()
        => throw new NotImplementedException();

        [HttpGet("my-history")]
        [Authorize(Roles = "Driver")]
        public Task<IActionResult> GetMyHistory()
            => throw new NotImplementedException();

        [HttpGet("drivers/{driverId:int}")]
        [Authorize(Roles = "SafetyManager,Admin")]
        public Task<IActionResult> GetDriverScore(int driverId)
            => throw new NotImplementedException();

        [HttpGet("drivers/{driverId:int}/history")]
        [Authorize(Roles = "SafetyManager,Admin")]
        public Task<IActionResult> GetDriverHistory(int driverId)
            => throw new NotImplementedException();

        [HttpPost("recalculate/{driverId:int}")]
        [Authorize(Roles = "Admin")]
        public Task<IActionResult> RecalculateDriver(int driverId)
            => throw new NotImplementedException();

        [HttpPost("recalculate-all")]
        [Authorize(Roles = "Admin")]
        public Task<IActionResult> RecalculateAll()
            => throw new NotImplementedException();
    }
}
