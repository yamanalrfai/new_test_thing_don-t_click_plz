using Moq;
using SafeDrive.Core.DTOs.Coaching;
using SafeDrive.Core.DTOs.Notifications;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using SafeDrive.Infra.Service;

namespace SafeDrive.Tests.Coaching;

public class CoachingServiceTests
{
    private readonly Mock<ICoachingSessionRepository> _sessions = new();
    private readonly Mock<INotificationService> _notifications = new();
    private readonly Mock<IUserRepository> _users = new();

    private CoachingService CreateService()
    {
        _notifications
            .Setup(x => x.CreateAsync(
                It.IsAny<int>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>()))
            .ReturnsAsync((
                int userId,
                string title,
                string message,
                string? link) =>
                new NotificationResponseDto(
                    1,
                    userId,
                    title,
                    message,
                    link,
                    false,
                    DateTime.UtcNow));

        return new CoachingService(
            _sessions.Object,
            _notifications.Object,
            _users.Object
        );
    }

    private static User MakeDriver(int id = 10, string role = "Driver", bool isActive = true) => new()
    {
        Id = id,
        FullName = "Driver One",
        IsActive = isActive,
        Role = new Role { Id = 3, Name = role }
    };

    [Fact]
    public async Task ScheduleAsync_ValidRequest_CreatesSessionAndNotifiesDriver()
    {
        var future = DateTime.UtcNow.AddDays(2);
        var dto = new ScheduleCoachingDto(10, future, "  Speeding review  ", [1, 2]);
        _users.Setup(x => x.GetUserByIdAsync(10)).ReturnsAsync(MakeDriver());
        _sessions.Setup(x => x.GetDriverEventsAsync(10, dto.DrivingEventIds))
            .ReturnsAsync([new DrivingEvent { Id = 1 }, new DrivingEvent { Id = 2 }]);
        _sessions.Setup(x => x.CreateAsync(It.IsAny<CoachingSession>()))
            .ReturnsAsync((CoachingSession s) =>
            {
                s.Id = 42;
                return s;
            });
        

        var result = await CreateService().ScheduleAsync(5, dto);

        Assert.Equal(42, result.Id);
        Assert.Equal(CoachingStatus.Scheduled, result.Status);
        Assert.Equal("Speeding review", result.Topic);
        _notifications.Verify(x => x.CreateAsync(
    10,
    "Coaching session scheduled",
    It.IsAny<string>(),
    "/coaching/42"), Times.Once);
    }

    [Fact]
    public async Task ScheduleAsync_PastDate_ThrowsArgumentException()
    {
        var dto = new ScheduleCoachingDto(10, DateTime.UtcNow.AddHours(-1), "Topic", [1]);

        await Assert.ThrowsAsync<ArgumentException>(() => CreateService().ScheduleAsync(5, dto));
    }

    [Fact]
    public async Task ScheduleAsync_DriverNotFound_ThrowsNotFoundException()
    {
        var dto = new ScheduleCoachingDto(99, DateTime.UtcNow.AddDays(1), "Topic", [1]);
        _users.Setup(x => x.GetUserByIdAsync(99)).ReturnsAsync((User?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => CreateService().ScheduleAsync(5, dto));
    }

    [Fact]
    public async Task ScheduleAsync_NonDriverUser_ThrowsArgumentException()
    {
        var dto = new ScheduleCoachingDto(10, DateTime.UtcNow.AddDays(1), "Topic", [1]);
        _users.Setup(x => x.GetUserByIdAsync(10)).ReturnsAsync(MakeDriver(role: "Admin"));

        await Assert.ThrowsAsync<ArgumentException>(() => CreateService().ScheduleAsync(5, dto));
    }

    [Fact]
    public async Task ScheduleAsync_InactiveDriver_ThrowsArgumentException()
    {
        var dto = new ScheduleCoachingDto(10, DateTime.UtcNow.AddDays(1), "Topic", [1]);
        _users.Setup(x => x.GetUserByIdAsync(10)).ReturnsAsync(MakeDriver(isActive: false));

        await Assert.ThrowsAsync<ArgumentException>(() => CreateService().ScheduleAsync(5, dto));
    }

    [Fact]
    public async Task ScheduleAsync_EventsNotOwnedByDriver_ThrowsArgumentException()
    {
        var dto = new ScheduleCoachingDto(10, DateTime.UtcNow.AddDays(1), "Topic", [1, 2]);
        _users.Setup(x => x.GetUserByIdAsync(10)).ReturnsAsync(MakeDriver());
        _sessions.Setup(x => x.GetDriverEventsAsync(10, dto.DrivingEventIds))
            .ReturnsAsync([new DrivingEvent { Id = 1 }]);

        await Assert.ThrowsAsync<ArgumentException>(() => CreateService().ScheduleAsync(5, dto));
    }

    [Fact]
    public async Task RescheduleAsync_ScheduledSession_UpdatesDateAndNotifiesDriver()
    {
        var newDate = DateTime.UtcNow.AddDays(4);
        var session = new CoachingSession
        {
            Id = 7,
            DriverId = 10,
            ManagerId = 5,
            Topic = "Braking",
            ScheduledAt = DateTime.UtcNow.AddDays(1),
            Status = CoachingStatus.Scheduled
        };
        _sessions.Setup(x => x.GetByIdAsync(7)).ReturnsAsync(session);

        var result = await CreateService().RescheduleAsync(7, new RescheduleCoachingDto(newDate));

        Assert.Equal(newDate, result.ScheduledAt);
        _sessions.Verify(x => x.UpdateAsync(session), Times.Once);
        _notifications.Verify(x => x.CreateAsync(
    10,
    "Coaching session rescheduled",
    It.IsAny<string>(),
    "/coaching/7"), Times.Once);
    }

    [Fact]
    public async Task RescheduleAsync_CompletedSession_ThrowsArgumentException()
    {
        var session = new CoachingSession
        {
            Id = 7,
            Status = CoachingStatus.Completed,
            ScheduledAt = DateTime.UtcNow.AddDays(-1)
        };
        _sessions.Setup(x => x.GetByIdAsync(7)).ReturnsAsync(session);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            CreateService().RescheduleAsync(7, new RescheduleCoachingDto(DateTime.UtcNow.AddDays(2))));
    }

    [Fact]
    public async Task CompleteAsync_AfterScheduledTimeWithNotes_MarksCompleted()
    {
        var session = new CoachingSession
        {
            Id = 7,
            DriverId = 10,
            Status = CoachingStatus.Scheduled,
            ScheduledAt = DateTime.UtcNow.AddHours(-1)
        };
        _sessions.Setup(x => x.GetByIdAsync(7)).ReturnsAsync(session);

        var result = await CreateService().CompleteAsync(7, new CompleteCoachingDto("  Discussed braking distance.  "));

        Assert.Equal(CoachingStatus.Completed, result.Status);
        Assert.Equal("Discussed braking distance.", result.Notes);
        _sessions.Verify(x => x.UpdateAsync(session), Times.Once);
    }

    [Fact]
    public async Task CompleteAsync_BeforeScheduledTime_ThrowsArgumentException()
    {
        var session = new CoachingSession
        {
            Id = 7,
            Status = CoachingStatus.Scheduled,
            ScheduledAt = DateTime.UtcNow.AddHours(2)
        };
        _sessions.Setup(x => x.GetByIdAsync(7)).ReturnsAsync(session);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            CreateService().CompleteAsync(7, new CompleteCoachingDto("Notes")));
    }

    [Fact]
    public async Task CompleteAsync_EmptyNotes_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            CreateService().CompleteAsync(7, new CompleteCoachingDto("   ")));
    }

    [Fact]
    public async Task MarkMissedAsync_AfterScheduledTime_MarksMissed()
    {
        var session = new CoachingSession
        {
            Id = 7,
            Status = CoachingStatus.Scheduled,
            ScheduledAt = DateTime.UtcNow.AddMinutes(-30)
        };
        _sessions.Setup(x => x.GetByIdAsync(7)).ReturnsAsync(session);

        var result = await CreateService().MarkMissedAsync(7);

        Assert.Equal(CoachingStatus.Missed, result.Status);
        _sessions.Verify(x => x.UpdateAsync(session), Times.Once);
    }

    [Fact]
    public async Task MarkMissedAsync_BeforeScheduledTime_ThrowsArgumentException()
    {
        var session = new CoachingSession
        {
            Id = 7,
            Status = CoachingStatus.Scheduled,
            ScheduledAt = DateTime.UtcNow.AddHours(1)
        };
        _sessions.Setup(x => x.GetByIdAsync(7)).ReturnsAsync(session);

        await Assert.ThrowsAsync<ArgumentException>(() => CreateService().MarkMissedAsync(7));
    }
}
