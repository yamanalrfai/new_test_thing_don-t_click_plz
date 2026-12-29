using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using SafeDrive.Infra.Service;
using Xunit;

namespace SafeDrive.Tests.Notifications;

public class NotificationServiceTests
{
    private readonly Mock<INotificationRepository> _repo = new();
    private readonly Mock<IUserRepository> _userRepo = new();
    private readonly Mock<IEmailService> _emailService = new();
    private readonly ILogger<NotificationService> _logger = NullLogger<NotificationService>.Instance;

    private NotificationService CreateService() =>
        new(_repo.Object, _userRepo.Object, _emailService.Object, _logger);

    [Fact]
    public async Task CreateAsync_SavesUnreadNotification_WithCorrectValues()
    {
        Notification? captured = null;
        _repo.Setup(r => r.CreateAsync(It.IsAny<Notification>()))
             .Callback<Notification>(n => captured = n)
             .ReturnsAsync((Notification n) => { n.Id = 7; return n; });

        var result = await CreateService().CreateAsync(
            userId: 5, title: "Dispute decided", message: "Your dispute was reviewed.", link: "/events/3");

        Assert.NotNull(captured);
        Assert.Equal(5, captured!.UserId);
        Assert.Equal("Dispute decided", captured.Title);
        Assert.Equal("/events/3", captured.Link);
        Assert.False(captured.IsRead);
        Assert.True((DateTime.UtcNow - captured.CreatedAt).TotalSeconds < 5);

        _repo.Verify(r => r.CreateAsync(It.IsAny<Notification>()), Times.Once);
        Assert.Equal(7, result.Id);
    }

    [Fact]
    public async Task GetMineAsync_ReturnsMappedNotifications_ForTheGivenUser()
    {
        var list = new List<Notification>
        {
            new() { Id = 1, UserId = 5, Title = "A", Message = "a", CreatedAt = DateTime.UtcNow },
            new() { Id = 2, UserId = 5, Title = "B", Message = "b", CreatedAt = DateTime.UtcNow }
        };
        _repo.Setup(r => r.GetByUserIdAsync(5, false)).ReturnsAsync(list);

        var result = await CreateService().GetMineAsync(5);

        Assert.Equal(2, result.Count);
        _repo.Verify(r => r.GetByUserIdAsync(5, false), Times.Once);
    }

    [Fact]
    public async Task GetMineAsync_PassesUnreadOnlyFilter_ToRepository()
    {
        _repo.Setup(r => r.GetByUserIdAsync(5, true)).ReturnsAsync(new List<Notification>());

        await CreateService().GetMineAsync(5, unreadOnly: true);

        _repo.Verify(r => r.GetByUserIdAsync(5, true), Times.Once);
        _repo.Verify(r => r.GetByUserIdAsync(5, false), Times.Never);
    }

    [Fact]
    public async Task GetUnreadCountAsync_ShouldReturnUnreadCount_ForGivenUser()
    {
        var userId = 10;
        var expectedCount = 4;

        _repo.Setup(r => r.GetUnreadCountAsync(userId))
             .ReturnsAsync(expectedCount);

        var result = await CreateService().GetUnreadCountAsync(userId);

        Assert.Equal(expectedCount, result);
        _repo.Verify(r => r.GetUnreadCountAsync(userId), Times.Once);
    }

    [Fact]
    public async Task GetUnreadCountAsync_ShouldReturnZero_WhenThereAreNoUnreadNotifications()
    {
        var userId = 10;

        _repo.Setup(r => r.GetUnreadCountAsync(userId))
             .ReturnsAsync(0);

        var result = await CreateService().GetUnreadCountAsync(userId);

        Assert.Equal(0, result);
        _repo.Verify(r => r.GetUnreadCountAsync(userId), Times.Once);
    }

    [Fact]
    public async Task MarkAsReadAsync_WhenNotificationNotFound_ThrowsNotFoundException()
    {
        _repo.Setup(r => r.GetByIdAsync(99))
             .ReturnsAsync((Notification?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => CreateService().MarkAsReadAsync(99, 1));

        _repo.Verify(r => r.UpdateAsync(It.IsAny<Notification>()), Times.Never);
    }

    [Fact]
    public async Task MarkAsReadAsync_WhenBelongsToAnotherUser_ThrowsForbiddenException()
    {
        var notification = new Notification
        {
            Id = 10,
            UserId = 2,
            IsRead = false
        };

        _repo.Setup(r => r.GetByIdAsync(10))
             .ReturnsAsync(notification);

        await Assert.ThrowsAsync<ForbiddenException>(() => CreateService().MarkAsReadAsync(10, 1));

        Assert.False(notification.IsRead);
        _repo.Verify(r => r.UpdateAsync(It.IsAny<Notification>()), Times.Never);
    }

    [Fact]
    public async Task MarkAsReadAsync_WhenUnreadAndOwnedByUser_MarksAsReadAndUpdates()
    {
        var notification = new Notification
        {
            Id = 10,
            UserId = 1,
            IsRead = false
        };

        _repo.Setup(r => r.GetByIdAsync(10))
             .ReturnsAsync(notification);

        await CreateService().MarkAsReadAsync(10, 1);

        Assert.True(notification.IsRead);
        _repo.Verify(r => r.UpdateAsync(notification), Times.Once);
    }

    [Fact]
    public async Task MarkAsReadAsync_WhenAlreadyRead_KeepsIsReadTrue()
    {
        var notification = new Notification
        {
            Id = 10,
            UserId = 1,
            IsRead = true
        };

        _repo.Setup(r => r.GetByIdAsync(10))
             .ReturnsAsync(notification);

        await CreateService().MarkAsReadAsync(10, 1);

        Assert.True(notification.IsRead);
        _repo.Verify(r => r.UpdateAsync(notification), Times.Never);
    }

    [Fact]
    public async Task MarkAllAsReadAsync_CallsRepositoryWithUserId()
    {
        _repo.Setup(r => r.MarkAllAsReadAsync(1))
             .Returns(Task.CompletedTask);

        await CreateService().MarkAllAsReadAsync(1);

        _repo.Verify(r => r.MarkAllAsReadAsync(1), Times.Once);
    }
}