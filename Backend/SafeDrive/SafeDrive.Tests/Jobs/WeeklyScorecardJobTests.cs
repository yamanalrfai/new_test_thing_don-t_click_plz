using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SafeDrive.API.Jobs;
using SafeDrive.Core.DTOs.WeeklyScorecards;
using SafeDrive.Core.Service;
using Xunit;

namespace SafeDrive.Tests.Jobs;

public class WeeklyScorecardJobTests
{
    [Fact]
    public async Task ExecuteAsync_RequestsThePreviousCompletedJordanWeek()
    {
        var service = new Mock<IWeeklyScorecardService>();
        DateTime actualFrom = default;
        DateTime actualTo = default;
        service.Setup(s => s.GetWeeklyScorecardsAsync(
                It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .Callback<DateTime, DateTime>((from, to) =>
            {
                actualFrom = from;
                actualTo = to;
            })
            .ReturnsAsync(new List<WeeklyScorecardDto>());

        var job = new WeeklyScorecardJob(
            service.Object,
            NullLogger<WeeklyScorecardJob>.Instance);

        var beforeUtc = DateTime.UtcNow;
        await job.ExecuteAsync();
        var afterUtc = DateTime.UtcNow;

        var tz = TimeZoneInfo.FindSystemTimeZoneById("Asia/Amman");
        var expectedBefore = PreviousWeek(beforeUtc, tz);
        var expectedAfter = PreviousWeek(afterUtc, tz);

        // The slight 'before/after' allowance avoids midnight-boundary flakiness.
        Assert.True(
            (actualFrom == expectedBefore.from && actualTo == expectedBefore.to) ||
            (actualFrom == expectedAfter.from && actualTo == expectedAfter.to));
        Assert.Equal(DateTimeKind.Utc, actualFrom.Kind);
        Assert.Equal(DateTimeKind.Utc, actualTo.Kind);
        Assert.Equal(TimeSpan.FromDays(7), actualTo - actualFrom);
        service.Verify(s => s.GetWeeklyScorecardsAsync(
            It.IsAny<DateTime>(), It.IsAny<DateTime>()), Times.Once);
    }

    private static (DateTime from, DateTime to) PreviousWeek(
        DateTime nowUtc, TimeZoneInfo jordanTimeZone)
    {
        var jordanNow = TimeZoneInfo.ConvertTimeFromUtc(nowUtc, jordanTimeZone);
        var currentSunday = jordanNow.Date.AddDays(-(int)jordanNow.DayOfWeek);
        var previousSunday = currentSunday.AddDays(-7);
        return (
            TimeZoneInfo.ConvertTimeToUtc(
                DateTime.SpecifyKind(previousSunday, DateTimeKind.Unspecified),
                jordanTimeZone),
            TimeZoneInfo.ConvertTimeToUtc(
                DateTime.SpecifyKind(currentSunday, DateTimeKind.Unspecified),
                jordanTimeZone));
    }
}
