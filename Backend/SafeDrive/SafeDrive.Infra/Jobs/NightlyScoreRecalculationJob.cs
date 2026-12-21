using SafeDrive.Core.Service;

namespace SafeDrive.Infra.Jobs
{
    public class NightlyScoreRecalculationJob(
        IScoringService scoringService,
        IBadgeService? badgeService = null)
    {
        public async Task ExecuteAsync()
        {
            await scoringService.RecalculateAllDriversAsync();

            if (badgeService is not null)
                await badgeService.EvaluateAndAwardBadgesAsync();
        }
    }
}
