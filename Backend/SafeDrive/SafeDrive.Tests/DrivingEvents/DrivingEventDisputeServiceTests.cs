using Moq;
using SafeDrive.Core.DTOs.DrivingEvents;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Repository;
using SafeDrive.Infra.Service;

namespace SafeDrive.Tests.DrivingEvents;

public class DrivingEventDisputeServiceTests
{
    private readonly Mock<IDrivingEventRepository> _events = new();
    private readonly Mock<INotificationRepository> _notifications = new();
    private readonly Mock<IUserRepository> _users = new();

    private DrivingEventDisputeService CreateService() =>
        new(_events.Object, _notifications.Object, _users.Object);

    private static DrivingEvent MakeEvent(
        int driverId = 10,
        EventReviewStatus status = EventReviewStatus.New,
        DateTime? occurredAt = null) => new()
    {
        Id = 1,
        TripId = 5,
        Type = EventType.Speeding,
        Severity = SeverityLevel.Medium,
        SpeedKmh = 95,
        Latitude = 31.95,
        Longitude = 35.91,
        OccurredAt = occurredAt ?? DateTime.UtcNow.AddDays(-2),
        ReviewStatus = status,
        Trip = new Trip
        {
            Id = 5,
            DriverId = driverId,
            Driver = new User { Id = driverId, FullName = "Ali Ahmad" }
        }
    };

    [Fact]
    public async Task DisputeAsync_ValidEvent_SetsDisputedAndNotifiesOnlyActiveManagers()
    {
        var ev = MakeEvent(driverId: 10, status: EventReviewStatus.New);
        _events.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(ev);
        _users.Setup(x => x.GetUsersByRoleAsync("SafetyManager")).ReturnsAsync(
        [
            new User { Id = 20, FullName = "Active Manager", IsActive = true },
            new User { Id = 21, FullName = "Inactive Manager", IsActive = false }
        ]);
        _users.Setup(x => x.GetUsersByRoleAsync("Admin"))
    .ReturnsAsync(new List<User>
    {
        new User { Id = 30, FullName = "Admin", IsActive = true }
    });
        _notifications.Setup(x => x.CreateAsync(It.IsAny<Notification>()))
            .ReturnsAsync((Notification n) => n);

        var result = await CreateService().DisputeAsync(1, 10, new DisputeEventDto("  GPS glitch on highway  "));

        Assert.Equal(EventReviewStatus.Disputed, result.ReviewStatus);
        Assert.Equal("GPS glitch on highway", ev.DisputeReason);
        _events.Verify(x => x.UpdateAsync(ev), Times.Once);
        _notifications.Verify(x => x.CreateAsync(It.Is<Notification>(n => n.UserId == 20)), Times.Once);
        _notifications.Verify(x => x.CreateAsync(It.Is<Notification>(n => n.UserId == 21)), Times.Never);
        _notifications.Verify(x => x.CreateAsync(It.Is<Notification>(n => n.UserId == 30)), Times.Once);
    }

    [Fact]
    public async Task DisputeAsync_EventNotFound_ThrowsNotFoundException()
    {
        _events.Setup(x => x.GetByIdAsync(99)).ReturnsAsync((DrivingEvent?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            CreateService().DisputeAsync(99, 10, new DisputeEventDto("Valid reason here")));
    }

    [Fact]
    public async Task DisputeAsync_DifferentDriver_ThrowsUnauthorizedAccessException()
    {
        _events.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(MakeEvent(driverId: 10));

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            CreateService().DisputeAsync(1, 99, new DisputeEventDto("Valid reason here")));
    }

    [Fact]
    public async Task DisputeAsync_OlderThan7Days_ThrowsArgumentException()
    {
        var oldEvent = MakeEvent(occurredAt: DateTime.UtcNow.AddDays(-8));
        _events.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(oldEvent);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            CreateService().DisputeAsync(1, 10, new DisputeEventDto("Valid reason here")));
    }

    [Theory]
    [InlineData(EventReviewStatus.Disputed)]
    [InlineData(EventReviewStatus.Accepted)]
    [InlineData(EventReviewStatus.Dismissed)]
    public async Task DisputeAsync_NonDisputableStatus_ThrowsArgumentException(EventReviewStatus status)
    {
        _events.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(MakeEvent(status: status));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            CreateService().DisputeAsync(1, 10, new DisputeEventDto("Valid reason here")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    public async Task DisputeAsync_InvalidReason_ThrowsArgumentException(string reason)
    {
        _events.Setup(x => x.GetByIdAsync(1)).ReturnsAsync(MakeEvent());

        await Assert.ThrowsAsync<ArgumentException>(() =>
            CreateService().DisputeAsync(1, 10, new DisputeEventDto(reason)));
    }
}
