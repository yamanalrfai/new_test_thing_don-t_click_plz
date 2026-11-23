using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SafeDrive.API.Controllers
{
    [ApiController]
    [Route("api/admin/jobs")]
    [Authorize(Roles = "Admin")]
    public class AdminJobsController : ControllerBase
    {
        [HttpPost("recalculate-scores")]
        public Task<IActionResult> RecalculateScores()
       => throw new NotImplementedException();

        [HttpPost("weekly-scorecards")]
        public Task<IActionResult> WeeklyScorecards()
            => throw new NotImplementedException();

        [HttpPost("flag-high-risk")]
        public Task<IActionResult> FlagHighRisk()
            => throw new NotImplementedException();
    }
}
