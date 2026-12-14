using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Exceptions;
using SafeDrive.Infra.Data;
using SafeDrive.Infra.Service;

namespace SafeDrive.Tests.Reports;

public class ReportServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _context;
    private readonly ReportService _service;

    public ReportServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new AppDbContext(options);
        _context.Database.EnsureCreated();

        _context.Roles.AddRange(
            new Role { Id = 1, Name = UserRoles.Driver },
            new Role { Id = 2, Name = UserRoles.SafetyManger });

        _context.Users.AddRange(
            new User
            {
                Id = 7,
                RoleId = 1,
                FullName = "Test Driver",
                Email = "driver7@safedrive.test",
                PhoneNumber = "123",
                PasswordHash = "hash",
                LicenceNumber = "LIC-7",
                CurrentScore = 88m,
                RiskLevel = RiskLevel.Low
            },
            new User
            {
                Id = 8,
                RoleId = 1,
                FullName = "Other Driver",
                Email = "driver8@safedrive.test",
                PhoneNumber = "456",
                PasswordHash = "hash",
                CurrentScore = 70m,
                RiskLevel = RiskLevel.High
            },
            new User
            {
                Id = 20,
                RoleId = 2,
                FullName = "Safety Manager",
                Email = "manager@safedrive.test",
                PhoneNumber = "789",
                PasswordHash = "hash"
            });

        _context.Vehicles.Add(new Vehicle
        {
            Id = 1,
            PlateNumber = "SD-001",
            Model = "Test Vehicle",
            Type = VehicleType.Car,
            Year = 2026
        });

        _context.Trips.AddRange(
            new Trip
            {
                Id = 101,
                DriverId = 7,
                VehicleId = 1,
                StartedAt = new DateTime(2026, 12, 2, 8, 0, 0, DateTimeKind.Utc),
                EndedAt = new DateTime(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc),
                DistanceKm = 12.5m,
                Score = 90m,
                Status = TripStatus.Completed
            },
            new Trip
            {
                Id = 102,
                DriverId = 7,
                VehicleId = 1,
                StartedAt = new DateTime(2026, 12, 8, 8, 0, 0, DateTimeKind.Utc),
                EndedAt = new DateTime(2026, 12, 8, 9, 30, 0, DateTimeKind.Utc),
                DistanceKm = 20m,
                Score = 86m,
                Status = TripStatus.Completed
            },
            new Trip
            {
                Id = 103,
                DriverId = 7,
                VehicleId = 1,
                StartedAt = new DateTime(2026, 11, 20, 8, 0, 0, DateTimeKind.Utc),
                EndedAt = new DateTime(2026, 11, 20, 9, 0, 0, DateTimeKind.Utc),
                DistanceKm = 100m,
                Score = 50m,
                Status = TripStatus.Completed
            });

        _context.SaveChanges();

        _context.DrivingEvents.AddRange(
            new DrivingEvent
            {
                Id = 201,
                TripId = 101,
                Type = EventType.Speeding,
                Severity = SeverityLevel.High,
                OccurredAt = new DateTime(2026, 12, 2, 8, 20, 0, DateTimeKind.Utc),
                ReviewStatus = EventReviewStatus.New
            },
            new DrivingEvent
            {
                Id = 202,
                TripId = 101,
                Type = EventType.Speeding,
                Severity = SeverityLevel.Medium,
                OccurredAt = new DateTime(2026, 12, 3, 8, 20, 0, DateTimeKind.Utc),
                ReviewStatus = EventReviewStatus.Accepted
            },
            new DrivingEvent
            {
                Id = 203,
                TripId = 102,
                Type = EventType.HarshBraking,
                Severity = SeverityLevel.High,
                OccurredAt = new DateTime(2026, 12, 8, 8, 30, 0, DateTimeKind.Utc),
                ReviewStatus = EventReviewStatus.New
            },
            new DrivingEvent
            {
                Id = 204,
                TripId = 102,
                Type = EventType.PhoneUse,
                Severity = SeverityLevel.High,
                OccurredAt = new DateTime(2026, 12, 8, 8, 40, 0, DateTimeKind.Utc),
                ReviewStatus = EventReviewStatus.Dismissed
            },
            new DrivingEvent
            {
                Id = 205,
                TripId = 103,
                Type = EventType.PhoneUse,
                Severity = SeverityLevel.High,
                OccurredAt = new DateTime(2026, 11, 20, 8, 40, 0, DateTimeKind.Utc),
                ReviewStatus = EventReviewStatus.New
            });

        _context.CoachingSessions.AddRange(
            new CoachingSession
            {
                Id = 301,
                DriverId = 7,
                ManagerId = 20,
                ScheduledAt = new DateTime(2026, 12, 5, 10, 0, 0, DateTimeKind.Utc),
                Topic = "Speed awareness",
                Status = CoachingStatus.Completed,
                Notes = "Discussed route patterns"
            },
            new CoachingSession
            {
                Id = 302,
                DriverId = 7,
                ManagerId = 20,
                ScheduledAt = new DateTime(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc),
                Topic = "Outside range",
                Status = CoachingStatus.Missed
            });

        _context.SaveChanges();
        _service = new ReportService(_context);
    }

    [Fact]
    public async Task GetDriverScorecardAsync_ReturnsTripsDistanceScoreEventsAndCoaching()
    {
        var result = await _service.GetDriverScorecardAsync(
            7,
            new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc));

        Assert.Equal(7, result.DriverId);
        Assert.Equal("Test Driver", result.DriverName);
        Assert.Equal(88m, result.Score);
        Assert.Equal("Low", result.RiskLevel);
        Assert.Equal(32.5m, result.TotalDistanceKm);
        Assert.Equal(new[] { 101, 102 }, result.Trips.Select(t => t.TripId));
        Assert.Equal(2, result.EventsByType.Single(e => e.EventType == "Speeding").Count);
        Assert.Equal(1, result.EventsByType.Single(e => e.EventType == "HarshBraking").Count);
        Assert.DoesNotContain(result.EventsByType, e => e.EventType == "PhoneUse");
        Assert.Single(result.CoachingSessions);
        Assert.Equal("Speed awareness", result.CoachingSessions[0].Topic);
    }

    [Fact]
    public async Task ExportPdfAsync_ReturnsValidPdfBytes()
    {
        var pdf = await _service.ExportPdfAsync(
            7,
            new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc));

        Assert.NotNull(pdf);
        Assert.True(pdf.Length > 100);
        Assert.Equal((byte)'%', pdf[0]);
        Assert.Equal((byte)'P', pdf[1]);
        Assert.Equal((byte)'D', pdf[2]);
        Assert.Equal((byte)'F', pdf[3]);
        Assert.Equal((byte)'-', pdf[4]);
    }

    [Fact]
    public async Task ExportExcelAsync_ReturnsValidXlsxBytes()
    {
        var xlsx = await _service.ExportExcelAsync(
            7,
            new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc));

        Assert.NotNull(xlsx);
        Assert.True(xlsx.Length > 100);
        Assert.Equal((byte)'P', xlsx[0]);
        Assert.Equal((byte)'K', xlsx[1]);
        Assert.Equal((byte)3, xlsx[2]);
        Assert.Equal((byte)4, xlsx[3]);

        using var workbook = new ClosedXML.Excel.XLWorkbook(new MemoryStream(xlsx));
        Assert.Contains(workbook.Worksheets, sheet => sheet.Name == "Summary");
        Assert.Contains(workbook.Worksheets, sheet => sheet.Name == "Trips");
        Assert.Contains(workbook.Worksheets, sheet => sheet.Name == "Events by Type");
        Assert.Contains(workbook.Worksheets, sheet => sheet.Name == "Coaching Sessions");
    }

    [Fact]
    public async Task GetDriverScorecardAsync_OutOfRangeDates_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _service.GetDriverScorecardAsync(
            7,
            new DateTime(2026, 12, 10),
            new DateTime(2026, 12, 1)));
    }

    [Fact]
    public async Task GetDriverScorecardAsync_DriverNotFound_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetDriverScorecardAsync(
            404,
            new DateTime(2026, 12, 1),
            new DateTime(2026, 12, 10)));
    }

    [Fact]
    public async Task GetDriverScorecardAsync_NoDataInRange_ReturnsEmptyCollections()
    {
        var result = await _service.GetDriverScorecardAsync(
            8,
            new DateTime(2026, 12, 1),
            new DateTime(2026, 12, 10));

        Assert.Equal(70m, result.Score);
        Assert.Equal("High", result.RiskLevel);
        Assert.Equal(0m, result.TotalDistanceKm);
        Assert.Empty(result.Trips);
        Assert.Empty(result.EventsByType);
        Assert.Empty(result.CoachingSessions);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }
}
