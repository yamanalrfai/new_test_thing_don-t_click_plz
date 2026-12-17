using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Service;

namespace SafeDrive.API.Controllers
{
    [ApiController]
    [Route("api/scores")]
    [Authorize]
    public class ScoresController(IDriverLeaderboardService leaderboardService) : ControllerBase
    {
        [HttpGet("leaderboard")]
        [Authorize(Roles = UserRoles.Admin + "," + UserRoles.SafetyManger + "," + UserRoles.Driver)]
        public async Task<IActionResult> GetLeaderboard()
            => Ok(await leaderboardService.GetTopDriversAsync());

        [HttpGet("my-ranking")]
        [Authorize(Roles = UserRoles.Driver)]
        public async Task<IActionResult> GetMyRanking()
        {
            var ranking = await leaderboardService.GetDriverRankingAsync(GetCurrentUserId());
            return ranking is null ? NotFound() : Ok(ranking);
        }

        [HttpGet("my-score")]
        [Authorize(Roles = UserRoles.Driver)]
        public Task<IActionResult> GetMyScore()
        => throw new NotImplementedException();

        [HttpGet("my-history")]
        [Authorize(Roles = UserRoles.Driver)]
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

        private int GetCurrentUserId()
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                        ?? User.FindFirst("sub")?.Value
                        ?? User.FindFirst("id")?.Value;

            if (int.TryParse(claim, out var id) && id > 0)
                return id;

            throw new UnauthorizedAccessException(
                "User identifier is missing or invalid in token.");
        }
    }
}
