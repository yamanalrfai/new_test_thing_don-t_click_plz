using SafeDrive.Core.DTOs.WeeklyScorecards;
using SafeDrive.Core.Enums;
using SafeDrive.Infra.Email;

namespace SafeDrive.Tests.Email;

// FR-27: weekly driver scorecard email template
public class WeeklyScorecardEmailTemplateTests
{
    private static readonly TimeZoneInfo Jordan = TimeZoneInfo.FindSystemTimeZoneById("Asia/Amman");

    // The weekly job uses Sunday 00:00 to the next Sunday 00:00, Jordan time, converted to UTC.
    private static readonly DateTime WeekStartUtc = TimeZoneInfo.ConvertTimeToUtc(
        new DateTime(2026, 12, 6, 0, 0, 0, DateTimeKind.Unspecified), Jordan);
    private static readonly DateTime WeekEndUtc = TimeZoneInfo.ConvertTimeToUtc(
        new DateTime(2026, 12, 13, 0, 0, 0, DateTimeKind.Unspecified), Jordan);

    private static WeeklyScorecardDto MakeScorecard(
        string name = "Sara Haddad",
        decimal? score = 82.5m,
        RiskLevel risk = RiskLevel.Low,
        params WeeklyEventTypeCountDto[] events) => new(
        DriverId: 7,
        DriverName: name,
        Email: "sara@example.com",
        CurrentScore: score,
        RiskLevel: risk,
        WeekStartUtc: WeekStartUtc,
        WeekEndUtc: WeekEndUtc,
        TopEventTypes: events.ToList());

    [Fact]
    public void Render_ShowsTheWeekInJordanTimeInTheSubject()
    {
        var (subject, _) = WeeklyScorecardEmailTemplate.Render(MakeScorecard());

        Assert.Contains("6 Dec 2026", subject);
        Assert.Contains("12 Dec 2026", subject); // last day of the week, not the exclusive end
        Assert.DoesNotContain("13 Dec 2026", subject);
    }

    [Fact]
    public void Render_ShowsNameScoreAndRiskLevel()
    {
        var (_, html) = WeeklyScorecardEmailTemplate.Render(MakeScorecard());

        Assert.Contains("Hi Sara Haddad", html);
        Assert.Contains("82.5", html);
        Assert.Contains("Low", html);
    }

    [Fact]
    public void Render_DriverWithoutData_ShowsNoData()
    {
        var (_, html) = WeeklyScorecardEmailTemplate.Render(
            MakeScorecard(score: null, risk: RiskLevel.NoData));

        Assert.Contains(">No data<", html);
        Assert.DoesNotContain("NoData", html);
    }

    [Fact]
    public void Render_ListsOnlyTheTopThreeEventTypesMostFrequentFirst()
    {
        var (_, html) = WeeklyScorecardEmailTemplate.Render(MakeScorecard(
            events:
            [
                new(EventType.SharpTurn, 1),
                new(EventType.Speeding, 9),
                new(EventType.PhoneUse, 4),
                new(EventType.HarshBraking, 6),
                new(EventType.HarshAcceleration, 0)
            ]));

        Assert.Contains("Speeding: 9", html);
        Assert.Contains("Harsh braking: 6", html);
        Assert.Contains("Phone use: 4", html);
        Assert.DoesNotContain("Sharp turn", html);
        Assert.DoesNotContain("Harsh acceleration", html);
        Assert.True(html.IndexOf("Speeding: 9", StringComparison.Ordinal)
                    < html.IndexOf("Harsh braking: 6", StringComparison.Ordinal));
        Assert.True(html.IndexOf("Harsh braking: 6", StringComparison.Ordinal)
                    < html.IndexOf("Phone use: 4", StringComparison.Ordinal));
    }

    [Fact]
    public void Render_NoEvents_ShowsAFriendlyMessageInsteadOfAnEmptyList()
    {
        var (_, html) = WeeklyScorecardEmailTemplate.Render(MakeScorecard(
            events: [new(EventType.Speeding, 0)]));

        Assert.Contains("No driving events were recorded this week", html);
        Assert.DoesNotContain("<ul>", html);
    }

    [Fact]
    public void Render_EncodesTheDriverNameSoItCannotInjectHtml()
    {
        var (_, html) = WeeklyScorecardEmailTemplate.Render(
            MakeScorecard(name: "<script>alert(1)</script> & Co"));

        Assert.DoesNotContain("<script>", html);
        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt; &amp; Co", html);
    }

    [Fact]
    public void Render_NullScorecard_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => WeeklyScorecardEmailTemplate.Render(null!));
    }
}
