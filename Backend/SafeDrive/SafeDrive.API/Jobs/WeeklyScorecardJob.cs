using SafeDrive.Core.Service;

namespace SafeDrive.API.Jobs;

public class WeeklyScorecardJob(
    IWeeklyScorecardService weeklyScorecardService,
    ILogger<WeeklyScorecardJob> logger)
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
            "{FromUtc} to {ToUtc}. " +
            "Emails have NOT been sent yet.",
            scorecards.Count,
            fromUtc,
            toUtc);

        // Email delivery will be added
    }
}
