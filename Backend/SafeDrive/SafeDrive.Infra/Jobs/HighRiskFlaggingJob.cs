using Hangfire;
using SafeDrive.Core.Service;
using SafeDrive.Infra.Service;

namespace SafeDrive.Infra.Jobs;

public sealed class HighRiskFlaggingJob(
    IScoringService scoringService)
{

    [AutomaticRetry(Attempts = 2)]
    [DisableConcurrentExecution(timeoutInSeconds: 120)]
    public Task ExecuteAsync()
    {
        return scoringService.FlagHighRiskDriversAsync();
    }
}