using System.Net;
using Hangfire;
using Microsoft.Extensions.Logging;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;

namespace SafeDrive.Infra.Email;

// FR-24 / FR-27: emails the same text as an in-app notification to its recipient.
// NotificationRepository queues one of these every time a notification is saved.
public class NotificationEmailJob(
    IUserRepository userRepository,
    IEmailService emailService,
    ILogger<NotificationEmailJob> logger)
{
    private const string FallbackSubject = "SafeDrive notification";

    [AutomaticRetry(Attempts = 3)]
    public async Task SendAsync(int userId, string title, string message)
    {
        var user = await userRepository.GetUserByIdAsync(userId);

        // Retrying cannot fix these, so skip quietly instead of throwing.
        if (user is null || !user.IsActive || string.IsNullOrWhiteSpace(user.Email))
        {
            logger.LogWarning(
                "Notification email skipped: user {UserId} is missing, inactive or has no email.",
                userId);
            return;
        }

        await emailService.SendAsync(
            user.Email,
            ToSingleLine(title),
            RenderBody(title, message));
    }

    // Both texts may contain user-supplied values (for example a driver's name),
    // so everything is HTML-encoded before it goes into the email.
    public static string RenderBody(string title, string message) =>
        "<div style=\"font-family:Arial,Helvetica,sans-serif;max-width:560px;color:#1f2933\">" +
        $"<h2 style=\"margin-bottom:4px\">{Encode(title)}</h2>" +
        $"<p>{Encode(message)}</p>" +
        "<p style=\"color:#7b8794;font-size:12px\">This is an automated message from SafeDrive.</p>" +
        "</div>";

    // A subject must stay on one line, whatever the notification title contains.
    private static string ToSingleLine(string? title)
    {
        var subject = string.Join(
            ' ',
            (title ?? string.Empty).Split(
                (char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return subject.Length == 0 ? FallbackSubject : subject;
    }

    private static string Encode(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);
}
