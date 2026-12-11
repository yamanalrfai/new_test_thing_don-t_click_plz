using Moq;
using SafeDrive.Core.Service;
using SafeDrive.Infra.Jobs;

namespace SafeDrive.Tests.Jobs;

public class NightlyScoreRecalculationJobTests
{
    [Fact]
    public async Task ExecuteAsync_RecalculatesAllDrivers()
    {
        var scoringService = new Mock<IScoringService>();
        var job = new NightlyScoreRecalculationJob(scoringService.Object);

        await job.ExecuteAsync();

        scoringService.Verify(s => s.RecalculateAllDriversAsync(), Times.Once);
    }
}