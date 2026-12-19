using Moq;
using SafeDrive.Core.DTOs.Badges;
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

    [Fact]
    public async Task ExecuteAsync_EvaluatesAndAwardsBadgesImmediatelyAfterScoreRecalculation()
    {
        var sequence = new MockSequence();
        var scoringService = new Mock<IScoringService>(MockBehavior.Strict);
        var badgeService = new Mock<IBadgeService>(MockBehavior.Strict);

        scoringService
            .InSequence(sequence)
            .Setup(s => s.RecalculateAllDriversAsync())
            .Returns(Task.CompletedTask);

        badgeService
            .InSequence(sequence)
            .Setup(b => b.EvaluateAndAwardBadgesAsync())
            .ReturnsAsync(Array.Empty<DriverBadgeResponseDto>());

        var job = new NightlyScoreRecalculationJob(scoringService.Object, badgeService.Object);

        await job.ExecuteAsync();

        scoringService.Verify(s => s.RecalculateAllDriversAsync(), Times.Once);
        badgeService.Verify(b => b.EvaluateAndAwardBadgesAsync(), Times.Once);
    }

    [Fact]
    public async Task BadgeEvaluationJob_ExecuteAsync_EvaluatesAndAwardsBadges()
    {
        var badgeService = new Mock<IBadgeService>();
        badgeService
            .Setup(b => b.EvaluateAndAwardBadgesAsync())
            .ReturnsAsync(Array.Empty<DriverBadgeResponseDto>());

        var job = new BadgeEvaluationJob(badgeService.Object);

        await job.ExecuteAsync();

        badgeService.Verify(b => b.EvaluateAndAwardBadgesAsync(), Times.Once);
    }
}
