using System.Globalization;
using System.Net;
using System.Text;
using SafeDrive.Core.DTOs.WeeklyScorecards;
using SafeDrive.Core.Enums;

namespace SafeDrive.Infra.Email;

// Builds the weekly scorecard email for one driver. It only renders text:
// sending is done by IEmailService, and scheduling by the weekly job.
public static class WeeklyScorecardEmailTemplate
{
    public const int TopEventTypesShown = 3;

    public static (string Subject, string HtmlBody) Render(WeeklyScorecardDto scorecard)
    {
        ArgumentNullException.ThrowIfNull(scorecard);

        var timeZone = FindJordanTimeZone();
        var weekStart = TimeZoneInfo.ConvertTimeFromUtc(
            AsUtc(scorecard.WeekStartUtc), timeZone);
        // The week end is exclusive (next Sunday 00:00), so show the last day.
        var weekEnd = TimeZoneInfo.ConvertTimeFromUtc(
            AsUtc(scorecard.WeekEndUtc), timeZone).AddDays(-1);

        var range = string.Create(CultureInfo.InvariantCulture,
            $"{weekStart:d MMM yyyy} – {weekEnd:d MMM yyyy}");
        var subject = $"Your SafeDrive weekly scorecard ({range})";

        var score = scorecard.CurrentScore.HasValue
            ? scorecard.CurrentScore.Value.ToString("0.##", CultureInfo.InvariantCulture)
            : "No data";

        var html = new StringBuilder();
        html.Append("<div style=\"font-family:Arial,Helvetica,sans-serif;max-width:560px;color:#1f2933\">");
        html.Append($"<h2 style=\"margin-bottom:4px\">Hi {Encode(scorecard.DriverName)},</h2>");
        html.Append($"<p style=\"margin-top:0;color:#52606d\">Your SafeDrive scorecard for {Encode(range)}.</p>");
        html.Append("<table style=\"border-collapse:collapse;width:100%\">");
        html.Append(Row("Current score (last 30 days)", score));
        html.Append(Row("Risk level", RiskLabel(scorecard.RiskLevel)));
        html.Append("</table>");

        html.Append("<h3 style=\"margin-bottom:4px\">Top event types this week</h3>");
        var top = scorecard.TopEventTypes
            .Where(e => e.Count > 0)
            .OrderByDescending(e => e.Count)
            .ThenBy(e => e.EventType)
            .Take(TopEventTypesShown)
            .ToList();

        if (top.Count == 0)
        {
            html.Append("<p>No driving events were recorded this week. Keep it up!</p>");
        }
        else
        {
            html.Append("<ul>");
            foreach (var item in top)
                html.Append($"<li>{Encode(EventLabel(item.EventType))}: {item.Count}</li>");
            html.Append("</ul>");
        }

        html.Append("<p style=\"color:#7b8794;font-size:12px\">This is an automated message from SafeDrive.</p>");
        html.Append("</div>");

        return (subject, html.ToString());
    }

    private static string Row(string label, string value) =>
        "<tr>" +
        $"<td style=\"padding:6px 8px;border-bottom:1px solid #e4e7eb\">{Encode(label)}</td>" +
        $"<td style=\"padding:6px 8px;border-bottom:1px solid #e4e7eb;font-weight:bold\">{Encode(value)}</td>" +
        "</tr>";

    private static string RiskLabel(RiskLevel risk) =>
        risk == RiskLevel.NoData ? "No data" : risk.ToString();

    // "HarshBraking" -> "Harsh braking"
    private static string EventLabel(EventType type)
    {
        var name = type.ToString();
        var label = new StringBuilder(name.Length + 2);
        for (var i = 0; i < name.Length; i++)
        {
            if (i > 0 && char.IsUpper(name[i]))
                label.Append(' ').Append(char.ToLowerInvariant(name[i]));
            else
                label.Append(name[i]);
        }
        return label.ToString();
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);

    private static DateTime AsUtc(DateTime value) =>
        value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private static TimeZoneInfo FindJordanTimeZone()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Asia/Amman"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.Utc; }
    }
}
