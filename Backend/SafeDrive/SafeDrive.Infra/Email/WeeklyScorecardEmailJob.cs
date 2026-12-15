using Hangfire;
using Microsoft.Extensions.Logging;
using SafeDrive.Core.DTOs.WeeklyScorecards;
using SafeDrive.Core.Service;

namespace SafeDrive.Infra.Email;

// Sends ONE driver's weekly scorecard email. The weekly job queues one of these per
// driver, so a failed address is retried on its own and never re-sends to the others.
public class WeeklyScorecardEmailJob(
    IEmailService emailService,
    ILogger<WeeklyScorecardEmailJob> logger)
{
    [AutomaticRetry(Attempts = 3)]
    public async Task SendAsync(WeeklyScorecardDto scorecard)
    {
        ArgumentNullException.ThrowIfNull(scorecard);

        if (string.IsNullOrWhiteSpace(scorecard.Email))
        {
            // Retrying cannot fix a missing address, so do not throw.
            logger.LogWarning(
                "Weekly scorecard skipped: driver {DriverId} has no email address.",
                scorecard.DriverId);
            return;
        }

        var (subject, htmlBody) = WeeklyScorecardEmailTemplate.Render(scorecard);

        await emailService.SendAsync(scorecard.Email, subject, htmlBody);
    }
}
