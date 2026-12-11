using SafeDrive.Core.Service;

namespace SafeDrive.Infra.Jobs
{
    public class NightlyScoreRecalculationJob(IScoringService scoringService)
    {
        public Task ExecuteAsync() => scoringService.RecalculateAllDriversAsync();
    }
}
