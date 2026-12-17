using Hangfire;
using SafeDrive.Core.Service;
using SafeDrive.Infra.Email;

namespace SafeDrive.API.Jobs;

public class WeeklyScorecardJob(
    IWeeklyScorecardService weeklyScorecardService,
    ILogger<WeeklyScorecardJob> logger,
    IBackgroundJobClient? backgroundJobs = null)
{
    public async Task ExecuteAsync()
    {
        // 1. Get Jordan time zone
        var jordanTimeZone =
            TimeZoneInfo.FindSystemTimeZoneById("Asia/Amman");

        // 2. Get current date and time in Jordan
        var nowJordan = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow,
            jordanTimeZone);

        // 3. Find the most recent Sunday at 00:00
        var currentSunday = nowJordan.Date.AddDays(
            -(int)nowJordan.DayOfWeek);

        // 4. Find the previous Sunday at 00:00
        var previousSunday = currentSunday.AddDays(-7);

        // 5. Convert Jordan local dates to UTC
        var fromUtc = TimeZoneInfo.ConvertTimeToUtc(
            DateTime.SpecifyKind(
                previousSunday,
                DateTimeKind.Unspecified),
            jordanTimeZone);

        var toUtc = TimeZoneInfo.ConvertTimeToUtc(
            DateTime.SpecifyKind(
                currentSunday,
                DateTimeKind.Unspecified),
            jordanTimeZone);

        // 6. Generate weekly scorecards
        var scorecards =
            await weeklyScorecardService.GetWeeklyScorecardsAsync(
                fromUtc,
                toUtc);

        // 7. Log preparation result
        logger.LogInformation(
            "Prepared {Count} weekly scorecards for " +
            "{FromUtc} to {ToUtc}.",
            scorecards.Count,
            fromUtc,
            toUtc);

        // FR-27: queue one email job per driver (a failed address retries on its own).
        if (backgroundJobs is null)
            return;

        foreach (var scorecard in scorecards)
        {
            backgroundJobs.Enqueue<WeeklyScorecardEmailJob>(
                job => job.SendAsync(scorecard));
        }

        logger.LogInformation(
            "Queued {Count} weekly scorecard emails.",
            scorecards.Count);
    }
}
