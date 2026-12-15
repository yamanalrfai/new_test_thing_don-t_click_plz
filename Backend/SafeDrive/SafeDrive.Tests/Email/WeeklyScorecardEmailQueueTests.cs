using Hangfire;
using Hangfire.Common;
using Hangfire.States;
using Hangfire.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SafeDrive.API.Jobs;
using SafeDrive.Core.DTOs.WeeklyScorecards;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Service;
using SafeDrive.Infra.Email;

namespace SafeDrive.Tests.Email;

// FR-27: the weekly scorecard job queues one email per driver.
public class WeeklyScorecardEmailQueueTests
{
    private static WeeklyScorecardDto MakeScorecard(
        int driverId, string email = "driver@example.com") => new(
        DriverId: driverId,
        DriverName: $"Driver {driverId}",
        Email: email,
        CurrentScore: 88.5m,
        RiskLevel: RiskLevel.Low,
        WeekStartUtc: new DateTime(2026, 12, 5, 21, 0, 0, DateTimeKind.Utc),
        WeekEndUtc: new DateTime(2026, 12, 12, 21, 0, 0, DateTimeKind.Utc),
        TopEventTypes:
        [
            new(EventType.Speeding, 4),
            new(EventType.HarshBraking, 2)
        ]);

    private static WeeklyScorecardJob CreateWeeklyJob(
        List<WeeklyScorecardDto> scorecards, IBackgroundJobClient? jobs)
    {
        var service = new Mock<IWeeklyScorecardService>();
        service
            .Setup(s => s.GetWeeklyScorecardsAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync(scorecards);

        return new WeeklyScorecardJob(
            service.Object,
            NullLogger<WeeklyScorecardJob>.Instance,
            jobs);
    }

    [Fact]
    public async Task WeeklyJob_QueuesOneEmailJobPerDriver()
    {
        var queued = new List<Job>();
        var jobs = new Mock<IBackgroundJobClient>();
        jobs.Setup(j => j.Create(It.IsAny<Job>(), It.IsAny<IState>()))
            .Callback<Job, IState>((job, _) => queued.Add(job))
            .Returns("job-id");

        var first = MakeScorecard(1);
        var second = MakeScorecard(2);

        await CreateWeeklyJob([first, second], jobs.Object).ExecuteAsync();

        Assert.Equal(2, queued.Count);
        Assert.All(queued, job =>
        {
            Assert.Equal(typeof(WeeklyScorecardEmailJob), job.Type);
            Assert.Equal(nameof(WeeklyScorecardEmailJob.SendAsync), job.Method.Name);
        });
        Assert.Same(first, queued[0].Args[0]);
        Assert.Same(second, queued[1].Args[0]);
    }

    [Fact]
    public async Task WeeklyJob_NoDrivers_QueuesNothing()
    {
        var jobs = new Mock<IBackgroundJobClient>();

        await CreateWeeklyJob([], jobs.Object).ExecuteAsync();

        jobs.Verify(j => j.Create(It.IsAny<Job>(), It.IsAny<IState>()), Times.Never);
    }

    [Fact]
    public async Task WeeklyJob_WithoutJobClient_StillCompletesLikeBefore()
    {
        var exception = await Record.ExceptionAsync(
            () => CreateWeeklyJob([MakeScorecard(1)], jobs: null).ExecuteAsync());

        Assert.Null(exception);
    }

    [Fact]
    public void QueuedScorecard_SurvivesHangfireJobSerialization()
    {
        var scorecard = MakeScorecard(7);
        var job = Job.FromExpression<WeeklyScorecardEmailJob>(j => j.SendAsync(scorecard));

        var restored = InvocationData.SerializeJob(job).DeserializeJob();

        var result = Assert.IsType<WeeklyScorecardDto>(restored.Args[0]);
        Assert.Equal(7, result.DriverId);
        Assert.Equal("driver@example.com", result.Email);
        Assert.Equal(88.5m, result.CurrentScore);
        Assert.Equal(RiskLevel.Low, result.RiskLevel);
        Assert.Equal(scorecard.WeekStartUtc, result.WeekStartUtc);
        Assert.Equal(scorecard.WeekEndUtc, result.WeekEndUtc);
        Assert.Equal(
            [(EventType.Speeding, 4), (EventType.HarshBraking, 2)],
            result.TopEventTypes.Select(e => (e.EventType, e.Count)).ToArray());
    }

    [Fact]
    public async Task EmailJob_SendsTheRenderedScorecardToTheDriver()
    {
        var emails = new Mock<IEmailService>();
        var job = new WeeklyScorecardEmailJob(
            emails.Object, NullLogger<WeeklyScorecardEmailJob>.Instance);

        await job.SendAsync(MakeScorecard(7, "sara@example.com"));

        emails.Verify(e => e.SendAsync(
            "sara@example.com",
            It.Is<string>(subject => subject.StartsWith("Your SafeDrive weekly scorecard")),
            It.Is<string>(body => body.Contains("Hi Driver 7") && body.Contains("88.5")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task EmailJob_DriverWithoutEmail_SkipsWithoutFailingOrRetrying(string email)
    {
        var emails = new Mock<IEmailService>();
        var job = new WeeklyScorecardEmailJob(
            emails.Object, NullLogger<WeeklyScorecardEmailJob>.Instance);

        var exception = await Record.ExceptionAsync(() => job.SendAsync(MakeScorecard(7, email)));

        Assert.Null(exception);
        emails.Verify(e => e.SendAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EmailJob_WhenSendingFails_LetsHangfireRetryThisDriverOnly()
    {
        var emails = new Mock<IEmailService>();
        emails
            .Setup(e => e.SendAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("SMTP server is down."));
        var job = new WeeklyScorecardEmailJob(
            emails.Object, NullLogger<WeeklyScorecardEmailJob>.Instance);

        await Assert.ThrowsAsync<InvalidOperationException>(() => job.SendAsync(MakeScorecard(7)));
    }
}
