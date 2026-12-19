using Hangfire;
using SafeDrive.Core.Service;

namespace SafeDrive.Infra.Jobs;

public sealed class BadgeEvaluationJob(IBadgeService badgeService)
{
    [AutomaticRetry(Attempts = 2)]
    [DisableConcurrentExecution(timeoutInSeconds: 120)]
    public Task ExecuteAsync() => badgeService.EvaluateAndAwardBadgesAsync();
}
