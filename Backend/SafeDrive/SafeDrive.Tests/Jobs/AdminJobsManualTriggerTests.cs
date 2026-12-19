using Hangfire;
using Hangfire.Common;
using Hangfire.States;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Moq;
using SafeDrive.API.Controllers;
using SafeDrive.API.Jobs;
using SafeDrive.Infra.Jobs;
using Xunit;

namespace SafeDrive.Tests.Jobs;

public class AdminJobsManualTriggerTests
{
    [Fact]
    public void WeeklyScorecards_WhenDisabled_ReturnsConflictWithoutQueuing()
    {
        var jobs = new Mock<IBackgroundJobClient>();
        var controller = new AdminJobsController();

        var result = controller.WeeklyScorecards(
            jobs.Object, Config(enabled: false));

        Assert.IsType<ConflictObjectResult>(result);
        jobs.Verify(j => j.Create(
            It.IsAny<Job>(), It.IsAny<IState>()), Times.Never);
    }

    [Fact]
    public void WeeklyScorecards_WhenEnabled_QueuesJobAndReturnsAccepted()
    {
        var jobs = new Mock<IBackgroundJobClient>();
        jobs.Setup(j => j.Create(
                It.IsAny<Job>(), It.IsAny<IState>()))
            .Returns("test-job-123");
        var controller = new AdminJobsController();

        var result = controller.WeeklyScorecards(
            jobs.Object, Config(enabled: true));

        Assert.IsType<AcceptedResult>(result);
        jobs.Verify(j => j.Create(
            It.Is<Job>(job => job.Type == typeof(WeeklyScorecardJob)),
            It.Is<IState>(state => state.Name == EnqueuedState.StateName)),
            Times.Once);
    }

    [Fact]
    public void AdminJobsController_RequiresAdminRole()
    {
        var attribute = (AuthorizeAttribute?)Attribute.GetCustomAttribute(
            typeof(AdminJobsController), typeof(AuthorizeAttribute));

        Assert.NotNull(attribute);
        Assert.Equal("Admin", attribute.Roles);
    }

    [Fact]
    public void RecalculateScores_QueuesNightlyRecalculationAndReturnsAccepted()
    {
        var jobs = new Mock<IBackgroundJobClient>();
        jobs.Setup(j => j.Create(It.IsAny<Job>(), It.IsAny<IState>()))
            .Returns("score-job-123");
        var controller = new AdminJobsController();

        var result = controller.RecalculateScores(jobs.Object);

        Assert.IsType<AcceptedResult>(result);
        jobs.Verify(j => j.Create(
            It.Is<Job>(job => job.Type == typeof(NightlyScoreRecalculationJob)),
            It.Is<IState>(state => state.Name == EnqueuedState.StateName)),
            Times.Once);
    }

    [Fact]
    public void EvaluateBadges_QueuesBadgeEvaluationJobAndReturnsAccepted()
    {
        var jobs = new Mock<IBackgroundJobClient>();
        jobs.Setup(j => j.Create(It.IsAny<Job>(), It.IsAny<IState>()))
            .Returns("badge-job-123");
        var controller = new AdminJobsController();

        var result = controller.EvaluateBadges(jobs.Object);

        Assert.IsType<AcceptedResult>(result);
        jobs.Verify(j => j.Create(
            It.Is<Job>(job => job.Type == typeof(BadgeEvaluationJob)),
            It.Is<IState>(state => state.Name == EnqueuedState.StateName)),
            Times.Once);
    }

    private static IConfiguration Config(bool enabled) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["BackgroundJobs:EnableWeeklyScorecards"] = enabled.ToString()
            })
            .Build();
}
