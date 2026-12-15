using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SafeDrive.Core.DTOs.Reports;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Service;
using SafeDrive.Infra.Data;

namespace SafeDrive.Infra.Service;

public class ReportService(AppDbContext db) : IReportService
{
    public async Task<DriverScorecardReportDto> GetDriverScorecardAsync(
        int driverId,
        DateTime fromDate,
        DateTime toDate)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(driverId);

        if (fromDate == default || toDate == default || fromDate > toDate)
            throw new ArgumentException("A valid date range is required.");

        if ((toDate - fromDate).TotalDays > 366)
            throw new ArgumentException("Date range cannot exceed 366 days.");

        var fromInclusive = fromDate;
        var toInclusive = toDate.TimeOfDay == TimeSpan.Zero
            ? toDate.Date.AddDays(1).AddTicks(-1)
            : toDate;

        var driver = await db.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(u => u.Id == driverId);

        if (driver is null)
            throw new NotFoundException($"Driver {driverId} was not found.");

        var trips = await db.Trips
            .AsNoTracking()
            .Where(t => t.DriverId == driverId &&
                        t.StartedAt >= fromInclusive &&
                        t.StartedAt <= toInclusive)
            .OrderBy(t => t.StartedAt)
            .Select(t => new ReportTripDto(
                t.Id,
                t.StartedAt,
                t.EndedAt,
                t.DistanceKm,
                t.Score))
            .ToListAsync();

        var eventTypes = await db.DrivingEvents
            .AsNoTracking()
            .Where(e => e.Trip.DriverId == driverId &&
                        e.OccurredAt >= fromInclusive &&
                        e.OccurredAt <= toInclusive &&
                        e.ReviewStatus != EventReviewStatus.Dismissed)
            .Select(e => e.Type)
            .ToListAsync();

        var eventSummaries = eventTypes
            .GroupBy(type => type)
            .Select(group => new ReportEventSummaryDto(
                group.Key.ToString(),
                group.Count()))
            .OrderBy(summary => summary.EventType)
            .ToList();

        var coachingSessions = await db.CoachingSessions
            .AsNoTracking()
            .Where(c => c.DriverId == driverId &&
                        c.ScheduledAt >= fromInclusive &&
                        c.ScheduledAt <= toInclusive)
            .OrderBy(c => c.ScheduledAt)
            .Select(c => new ReportCoachingSessionDto(
                c.Id,
                c.ScheduledAt,
                c.Topic,
                c.Status,
                c.Notes))
            .ToListAsync();

        var totalDistance = trips.Sum(t => t.DistanceKm);

        return new DriverScorecardReportDto(
            driver.Id,
            driver.FullName,
            fromDate,
            toDate,
            driver.CurrentScore,
            driver.RiskLevel.ToString(),
            totalDistance,
            trips,
            eventSummaries,
            coachingSessions);
    }

    public async Task<byte[]> ExportPdfAsync(
        int driverId,
        DateTime fromDate,
        DateTime toDate)
    {
        var report = await GetDriverScorecardAsync(driverId, fromDate, toDate);

        QuestPDF.Settings.License = LicenseType.Community;

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header()
                    .Text("Driver Scorecard")
                    .SemiBold()
                    .FontSize(20)
                    .FontColor(Colors.Blue.Darken2);

                page.Content().Column(column =>
                {
                    column.Spacing(10);

                    column.Item().Text(text =>
                    {
                        text.Span("Driver: ").SemiBold();
                        text.Span(report.DriverName);
                    });
                    column.Item().Text(text =>
                    {
                        text.Span("Date range: ").SemiBold();
                        text.Span($"{report.FromDate:yyyy-MM-dd} to {report.ToDate:yyyy-MM-dd}");
                    });
                    column.Item().Text(text =>
                    {
                        text.Span("Score: ").SemiBold();
                        text.Span(report.Score.HasValue ? report.Score.Value.ToString("0.00") : "No data");
                        text.Span("  |  Risk level: ").SemiBold();
                        text.Span(report.RiskLevel);
                        text.Span("  |  Total distance: ").SemiBold();
                        text.Span($"{report.TotalDistanceKm:0.00} km");
                    });

                    column.Item().Text("Trips").SemiBold().FontSize(14);
                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(45);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(1);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Text("ID").SemiBold();
                            header.Cell().Text("Started").SemiBold();
                            header.Cell().Text("Ended").SemiBold();
                            header.Cell().Text("Distance").SemiBold();
                            header.Cell().Text("Score").SemiBold();
                        });

                        foreach (var trip in report.Trips)
                        {
                            table.Cell().Text(trip.TripId.ToString());
                            table.Cell().Text(trip.StartedAt.ToString("yyyy-MM-dd HH:mm"));
                            table.Cell().Text(trip.EndedAt?.ToString("yyyy-MM-dd HH:mm") ?? "In progress");
                            table.Cell().Text($"{trip.DistanceKm:0.00} km");
                            table.Cell().Text(trip.Score.ToString("0.00"));
                        }

                        if (report.Trips.Count == 0)
                            table.Cell().ColumnSpan(5).Text("No trips in this date range.");
                    });

                    column.Item().Text("Driving Events by Type").SemiBold().FontSize(14);
                    foreach (var eventSummary in report.EventsByType)
                    {
                        column.Item().Text($"{eventSummary.EventType}: {eventSummary.Count}");
                    }
                    if (report.EventsByType.Count == 0)
                        column.Item().Text("No driving events in this date range.");

                    column.Item().Text("Coaching Sessions").SemiBold().FontSize(14);
                    foreach (var session in report.CoachingSessions)
                    {
                        column.Item().Text(text =>
                        {
                            text.Span($"{session.ScheduledAt:yyyy-MM-dd HH:mm} - ").SemiBold();
                            text.Span($"{session.Topic} ({session.Status})");
                            if (!string.IsNullOrWhiteSpace(session.Notes))
                                text.Span($" - {session.Notes}");
                        });
                    }
                    if (report.CoachingSessions.Count == 0)
                        column.Item().Text("No coaching sessions in this date range.");
                });

                page.Footer()
                    .AlignCenter()
                    .Text(text =>
                    {
                        text.Span("SafeDrive - Page ");
                        text.CurrentPageNumber();
                        text.Span(" / ");
                        text.TotalPages();
                    });
            });
        });

        return await Task.FromResult(document.GeneratePdf());
    }

    public async Task<byte[]> ExportExcelAsync(
        int driverId,
        DateTime fromDate,
        DateTime toDate)
    {
        var report = await GetDriverScorecardAsync(driverId, fromDate, toDate);

        using var workbook = new XLWorkbook();

        var summary = workbook.Worksheets.Add("Summary");
        summary.Cell("A1").Value = "Driver Scorecard";
        summary.Range("A1:F1").Merge();
        summary.Cell("A1").Style.Font.Bold = true;
        summary.Cell("A1").Style.Font.FontSize = 16;

        summary.Cell("A3").Value = "Driver";
        summary.Cell("B3").Value = report.DriverName;
        summary.Cell("A4").Value = "Date Range";
        summary.Cell("B4").Value = $"{report.FromDate:yyyy-MM-dd} to {report.ToDate:yyyy-MM-dd}";
        summary.Cell("A5").Value = "Score";
        summary.Cell("B5").Value = report.Score.HasValue ? (double)report.Score.Value : (double?)null;
        summary.Cell("A6").Value = "Risk Level";
        summary.Cell("B6").Value = report.RiskLevel;
        summary.Cell("A7").Value = "Total Distance (km)";
        summary.Cell("B7").Value = (double)report.TotalDistanceKm;

        summary.Range("A3:A7").Style.Font.Bold = true;
        summary.Columns().AdjustToContents();

        var trips = workbook.Worksheets.Add("Trips");
        string[] tripHeaders = ["Trip ID", "Started At", "Ended At", "Distance (km)", "Score"];
        for (var i = 0; i < tripHeaders.Length; i++)
            trips.Cell(1, i + 1).Value = tripHeaders[i];

        for (var i = 0; i < report.Trips.Count; i++)
        {
            var trip = report.Trips[i];
            var row = i + 2;
            trips.Cell(row, 1).Value = trip.TripId;
            trips.Cell(row, 2).Value = trip.StartedAt;
            if (trip.EndedAt.HasValue)
                trips.Cell(row, 3).Value = trip.EndedAt.Value;
            trips.Cell(row, 4).Value = (double)trip.DistanceKm;
            trips.Cell(row, 5).Value = (double)trip.Score;
        }

        StyleHeaderRow(trips, tripHeaders.Length);
        trips.Columns().AdjustToContents();

        var events = workbook.Worksheets.Add("Events by Type");
        events.Cell("A1").Value = "Event Type";
        events.Cell("B1").Value = "Count";
        for (var i = 0; i < report.EventsByType.Count; i++)
        {
            events.Cell(i + 2, 1).Value = report.EventsByType[i].EventType;
            events.Cell(i + 2, 2).Value = report.EventsByType[i].Count;
        }
        StyleHeaderRow(events, 2);
        events.Columns().AdjustToContents();

        var coaching = workbook.Worksheets.Add("Coaching Sessions");
        string[] coachingHeaders = ["Session ID", "Scheduled At", "Topic", "Status", "Notes"];
        for (var i = 0; i < coachingHeaders.Length; i++)
            coaching.Cell(1, i + 1).Value = coachingHeaders[i];

        for (var i = 0; i < report.CoachingSessions.Count; i++)
        {
            var session = report.CoachingSessions[i];
            var row = i + 2;
            coaching.Cell(row, 1).Value = session.Id;
            coaching.Cell(row, 2).Value = session.ScheduledAt;
            coaching.Cell(row, 3).Value = session.Topic;
            coaching.Cell(row, 4).Value = session.Status.ToString();
            coaching.Cell(row, 5).Value = session.Notes ?? string.Empty;
        }
        StyleHeaderRow(coaching, coachingHeaders.Length);
        coaching.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return await Task.FromResult(stream.ToArray());
    }

    private static void StyleHeaderRow(IXLWorksheet worksheet, int columnCount)
    {
        var header = worksheet.Range(1, 1, 1, columnCount);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = XLColor.LightBlue;
        worksheet.Row(1).Height = 20;
    }
}
