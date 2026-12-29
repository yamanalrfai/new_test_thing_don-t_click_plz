using Hangfire;
using Hangfire.Common;
using Hangfire.States;
using Hangfire.Storage;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SafeDrive.Core.DTOs.DrivingEvents;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using SafeDrive.Infra.Data;
using SafeDrive.Infra.Email;
using SafeDrive.Infra.Repository;
using SafeDrive.Infra.Service;

namespace SafeDrive.Tests.Email;

// FR-27: emails for the FR-24 notification triggers.
public sealed class NotificationEmailTests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private AppDbContext _db = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        _db = new AppDbContext(
            new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

        await _db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE "Notifications" (
                "Id" INTEGER PRIMARY KEY AUTOINCREMENT,
                "UserId" INTEGER NOT NULL,
                "Title" TEXT NOT NULL,
                "Message" TEXT NOT NULL,
                "Link" TEXT NULL,
                "IsRead" INTEGER NOT NULL DEFAULT 0,
                "CreatedAt" TEXT NOT NULL
            );
            """);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    private static User MakeUser(int id, string email = "user@example.com", bool active = true) => new()
    {
        Id = id,
        FullName = $"User {id}",
        Email = email,
        IsActive = active
    };

    // ---------- NotificationEmailJob ----------

    private static (NotificationEmailJob Job, Mock<IEmailService> Email) CreateJob(User? user)
    {
        var users = new Mock<IUserRepository>();
        users.Setup(u => u.GetUserByIdAsync(It.IsAny<int>())).ReturnsAsync(user);
        var email = new Mock<IEmailService>();
        return (new NotificationEmailJob(
            users.Object, email.Object, NullLogger<NotificationEmailJob>.Instance), email);
    }

    [Fact]
    public async Task Job_SendsToTheUsersAddress()
    {
        var (job, email) = CreateJob(MakeUser(1, "driver@example.com"));

        await job.SendAsync(1, "Coaching scheduled", "See you Monday");

        email.Verify(e => e.SendAsync(
            "driver@example.com", "Coaching scheduled",
            It.Is<string>(b => b.Contains("See you Monday")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Job_HtmlEncodesTitleAndMessage()
    {
        var (job, email) = CreateJob(MakeUser(1));
        string? body = null;
        email.Setup(e => e.SendAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, string, string, CancellationToken>((_, _, b, _) => body = b)
            .Returns(Task.CompletedTask);

        await job.SendAsync(1, "<b>Hi</b>", "<script>alert(1)</script>");

        Assert.NotNull(body);
        Assert.DoesNotContain("<script>", body);
        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", body);
        Assert.DoesNotContain("<b>Hi</b>", body);
    }

    [Fact]
    public async Task Job_KeepsSubjectOnOneLine()
    {
        var (job, email) = CreateJob(MakeUser(1));

        await job.SendAsync(1, "Line one\r\nBcc: evil@example.com", "msg");

        email.Verify(e => e.SendAsync(
            It.IsAny<string>(),
            It.Is<string>(s => !s.Contains('\n') && !s.Contains('\r')),
            It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Job_BlankTitle_UsesDefaultSubject()
    {
        var (job, email) = CreateJob(MakeUser(1));

        await job.SendAsync(1, "  ", "msg");

        email.Verify(e => e.SendAsync(
            It.IsAny<string>(), "SafeDrive notification",
            It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(false, "user@example.com")]
    [InlineData(true, "  ")]
    public async Task Job_InactiveOrNoEmail_SkipsWithoutThrowing(bool _, string email)
    {
        var user = MakeUser(1, email, active: email.Trim().Length > 0 ? false : true);
        var (job, mail) = CreateJob(user);

        await job.SendAsync(1, "t", "m");

        mail.Verify(e => e.SendAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Job_MissingUser_SkipsWithoutThrowing()
    {
        var (job, mail) = CreateJob(null);

        await job.SendAsync(99, "t", "m");

        mail.Verify(e => e.SendAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    // ---------- NotificationRepository.CreateAsync funnel ----------

    [Fact]
    public async Task Create_SavesAndQueuesOneEmailJob()
    {
        var queued = new List<Job>();
        var jobs = new Mock<IBackgroundJobClient>();
        jobs.Setup(j => j.Create(It.IsAny<Job>(), It.IsAny<IState>()))
            .Callback<Job, IState>((job, _) => queued.Add(job))
            .Returns("id");
        var repo = new NotificationRepository(_db, jobs.Object);

        var saved = await repo.CreateAsync(new Notification
        {
            UserId = 7, Title = "Dispute submitted", Message = "Please review"
        });

        Assert.True(saved.Id > 0);
        var job = Assert.Single(queued);
        Assert.Equal(typeof(NotificationEmailJob), job.Type);
        Assert.Equal(new object?[] { 7, "Dispute submitted", "Please review" }, job.Args.ToArray());
    }

    [Fact]
    public async Task Create_WithoutJobClient_StillSaves()
    {
        var repo = new NotificationRepository(_db);

        var saved = await repo.CreateAsync(new Notification
        {
            UserId = 7, Title = "t", Message = "m"
        });

        Assert.Equal(1, await _db.Set<Notification>().CountAsync());
        Assert.True(saved.Id > 0);
    }

    [Fact]
    public async Task Create_WhenQueueingFails_NotificationIsStillSaved()
    {
        var jobs = new Mock<IBackgroundJobClient>();
        jobs.Setup(j => j.Create(It.IsAny<Job>(), It.IsAny<IState>()))
            .Throws(new InvalidOperationException("storage down"));
        var repo = new NotificationRepository(
            _db, jobs.Object, NullLogger<NotificationRepository>.Instance);

        var saved = await repo.CreateAsync(new Notification
        {
            UserId = 7, Title = "t", Message = "m"
        });

        Assert.True(saved.Id > 0);
        Assert.Equal(1, await _db.Set<Notification>().CountAsync());
    }

    // ---------- ScoringService: driver became High risk ----------

    private static (ScoringService Service, Mock<INotificationRepository> Notifications)
        CreateScoring(RiskLevel previous, decimal? newScore, bool withNotifications = true)
    {
        var trips = new Mock<ITripRepository>();
        var trip = new Trip
        {
            Score = newScore ?? 0m,
            DistanceKm = 10m,
            StartedAt = DateTime.UtcNow.AddHours(-2),
            EndedAt = DateTime.UtcNow.AddHours(-1),
            Status = TripStatus.Completed
        };
        trips.Setup(t => t.GetCompletedTripsForDriverAsync(
                It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync(newScore is null ? new List<Trip>() : new List<Trip> { trip });

        var users = new Mock<IUserRepository>();
        users.Setup(u => u.GetUserByIdAsync(5)).ReturnsAsync(
            new User { Id = 5, FullName = "Sam <Driver>", RiskLevel = previous });
        users.Setup(u => u.GetUsersByRoleAsync(UserRoles.SafetyManger)).ReturnsAsync(
        [
            MakeUser(10, "m1@example.com"),
            MakeUser(11, "m2@example.com", active: false)
        ]);
        users.Setup(u => u.GetUsersByRoleAsync(UserRoles.Admin))
    .ReturnsAsync(new List<User>());

        var notifications = new Mock<INotificationRepository>();
        notifications.Setup(n => n.CreateAsync(It.IsAny<Notification>()))
            .ReturnsAsync((Notification n) => n);

        var service = new ScoringService(
            trips.Object, new Mock<IDrivingEventRepository>().Object, users.Object,
            null, withNotifications ? notifications.Object : null);
        return (service, notifications);
    }

    [Theory]
    [InlineData(RiskLevel.Medium)]
    [InlineData(RiskLevel.Low)]
    [InlineData(RiskLevel.NoData)]
    public async Task Recalculate_BecameHigh_NotifiesOnlyActiveManagers(RiskLevel previous)
    {
        var (service, notifications) = CreateScoring(previous, 40m);

        await service.RecalculateDriverAsync(5);

        notifications.Verify(n => n.CreateAsync(It.Is<Notification>(x =>
            x.UserId == 10 && x.Title == "Driver became High risk")), Times.Once);
        notifications.Verify(n => n.CreateAsync(It.IsAny<Notification>()), Times.Once);
    }

    [Fact]
    public async Task Recalculate_AlreadyHigh_DoesNotNotifyAgain()
    {
        var (service, notifications) = CreateScoring(RiskLevel.High, 40m);

        await service.RecalculateDriverAsync(5);

        notifications.Verify(n => n.CreateAsync(It.IsAny<Notification>()), Times.Never);
    }

    [Theory]
    [InlineData(90)]
    [InlineData(70)]
    public async Task Recalculate_NotHigh_DoesNotNotify(int score)
    {
        var (service, notifications) = CreateScoring(RiskLevel.Low, score);

        await service.RecalculateDriverAsync(5);

        notifications.Verify(n => n.CreateAsync(It.IsAny<Notification>()), Times.Never);
    }

    [Fact]
    public async Task Recalculate_WithoutNotificationRepo_BehavesAsBefore()
    {
        var (service, _) = CreateScoring(RiskLevel.Medium, 40m, withNotifications: false);

        await service.RecalculateDriverAsync(5);
    }

    // ---------- FR-24 triggers wired to the notification funnel ----------

    private static (DrivingEventService Service, Mock<INotificationService> Notifications)
        CreateEventService(SeverityLevel severity, bool notificationsThrow = false)
    {
        var trips = new Mock<ITripRepository>();
        trips.Setup(r => r.GetByIdWithDriverAsync(20)).ReturnsAsync(new Trip
        {
            Id = 20, DriverId = 10,
            Driver = new User { Id = 10, FullName = "Ahmad" },
            StartedAt = DateTime.UtcNow.AddMinutes(-10),
            Status = TripStatus.InProgress
        });
        var events = new Mock<IDrivingEventRepository>();
        events.Setup(r => r.CreateAsync(It.IsAny<DrivingEvent>()))
            .ReturnsAsync((DrivingEvent e) => { e.Id = 77; return e; });
        var users = new Mock<IUserRepository>();
        users.Setup(u => u.GetUsersByRoleAsync(UserRoles.SafetyManger)).ReturnsAsync(
        [
            MakeUser(10, "m1@example.com"),
            MakeUser(11, "m2@example.com", active: false),
            MakeUser(12, "m3@example.com")
        ]);
        users.Setup(u => u.GetUsersByRoleAsync(UserRoles.Admin))
    .ReturnsAsync(new List<User>());
        var notifications = new Mock<INotificationService>();
        if (notificationsThrow)
            notifications.Setup(n => n.CreateAsync(
                    It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>()))
                .ThrowsAsync(new InvalidOperationException("boom"));

        var service = new DrivingEventService(
            events.Object, trips.Object, new Mock<IScoringService>().Object,
            notifications.Object, users.Object, new Mock<IDrivingEventPublisher>().Object,
            NullLogger<DrivingEventService>.Instance);
        return (service, notifications);
    }

    private static CreateDrivingEventDto MakeEventDto(SeverityLevel severity) =>
        new(EventType.Speeding, severity, 120, 31.95, 35.91, DateTime.UtcNow);

    [Fact]
    public async Task CreateEvent_HighSeverity_NotifiesActiveManagers()
    {
        var (service, notifications) = CreateEventService(SeverityLevel.High);

        await service.CreateAsync(20, 10, MakeEventDto(SeverityLevel.High));

        notifications.Verify(n => n.CreateAsync(
            It.IsIn(10, 12), "High-severity driving event",
            It.IsAny<string>(), "/events/77"), Times.Exactly(2));
        notifications.Verify(n => n.CreateAsync(
            11, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>()), Times.Never);
    }

    [Theory]
    [InlineData(SeverityLevel.Low)]
    [InlineData(SeverityLevel.Medium)]
    public async Task CreateEvent_NotHighSeverity_DoesNotNotify(SeverityLevel severity)
    {
        var (service, notifications) = CreateEventService(severity);

        await service.CreateAsync(20, 10, MakeEventDto(severity));

        notifications.Verify(n => n.CreateAsync(
            It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>()), Times.Never);
    }

    [Fact]
    public async Task CreateEvent_WhenNotifyingFails_EventIsStillCreated()
    {
        var (service, _) = CreateEventService(SeverityLevel.High, notificationsThrow: true);

        var result = await service.CreateAsync(20, 10, MakeEventDto(SeverityLevel.High));

        Assert.Equal(77, result.Id);
    }

    [Fact]
    public async Task NotificationService_Create_SavesThroughRepository()
    {
        var jobs = new Mock<IBackgroundJobClient>();
        var repo = new NotificationRepository(_db, jobs.Object);
        var service = new NotificationService(
     repo,
     new Mock<IUserRepository>().Object,
     new Mock<IEmailService>().Object,
     NullLogger<NotificationService>.Instance
 );

        var dto = await service.CreateAsync(7, "Dispute accepted", "Stays in your score", "/events/1");

        Assert.True(dto.Id > 0);
        Assert.Equal(7, dto.UserId);
        Assert.Equal("Dispute accepted", dto.Title);
        jobs.Verify(j => j.Create(It.IsAny<Job>(), It.IsAny<IState>()), Times.Once);
    }
}
