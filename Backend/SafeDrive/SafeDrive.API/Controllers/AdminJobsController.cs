using Hangfire;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeDrive.API.Jobs;
using SafeDrive.Infra.Jobs;

namespace SafeDrive.API.Controllers
{
    [ApiController]
    [Route("api/admin/jobs")]
    [Authorize(Roles = "Admin")]
    public class AdminJobsController : ControllerBase
    {
        [HttpPost("recalculate-scores")]
        public IActionResult RecalculateScores(
            [FromServices] IBackgroundJobClient backgroundJobs)
        {
            var jobId = backgroundJobs.Enqueue<NightlyScoreRecalculationJob>(
                job => job.ExecuteAsync());

            return Accepted(new
            {
                JobId = jobId,
                Message = "Score recalculation job queued successfully."
            });
        }


        [HttpPost("weekly-scorecards")]
        public IActionResult WeeklyScorecards(
            [FromServices] IBackgroundJobClient backgroundJobs,
            [FromServices] IConfiguration configuration)
        {
            var enabled = configuration.GetValue<bool>(
                "BackgroundJobs:EnableWeeklyScorecards", false);

            if (!enabled)
            {
                return Conflict(new
                {
                    Message = "Weekly scorecard delivery is not enabled yet."
                });
            }

            var jobId = backgroundJobs.Enqueue<WeeklyScorecardJob>(
                job => job.ExecuteAsync());

            return Accepted(new
            {
                JobId = jobId,
                Message = "Weekly scorecard job queued successfully."
            });
        }


        [HttpPost("flag-high-risk")]
        public IActionResult FlagHighRisk(
     [FromServices] IBackgroundJobClient backgroundJobs)
        {
            var jobId = backgroundJobs.Enqueue<HighRiskFlaggingJob>(
                job => job.ExecuteAsync());

            return Accepted(new
            {
                JobId = jobId,
                Message = "High-risk flagging job queued successfully."
            });
        }

        [HttpPost("evaluate-badges")]
        public IActionResult EvaluateBadges(
            [FromServices] IBackgroundJobClient backgroundJobs)
        {
            var jobId = backgroundJobs.Enqueue<BadgeEvaluationJob>(
                job => job.ExecuteAsync());

            return Accepted(new
            {
                JobId = jobId,
                Message = "Badge evaluation job queued successfully."
            });
        }
    }
}
