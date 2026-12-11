using Microsoft.Extensions.Logging;
using Hangfire;
using Hangfire.Common;
using Hangfire.States;
using Moq;
using SafeDrive.Core.DTOs.DrivingEvents;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using SafeDrive.Infra.Service;
using Xunit;
using DriverUser = SafeDrive.Core.Entities.User.User;

namespace SafeDrive.Tests.DrivingEvents;

public class DrivingEventServiceTests
{
    private readonly Mock<IDrivingEventRepository> _eventRepo = new();
    private readonly Mock<ITripRepository> _tripRepo = new();
    private readonly Mock<IScoringService> _scoringService = new();
    private readonly Mock<INotificationService> _notificationService = new();
    private readonly Mock<IUserRepository> _userRepo = new();
    private readonly Mock<IDrivingEventPublisher> _publisher = new();
    private readonly Mock<ILogger<DrivingEventService>> _logger = new();
    private readonly Mock<IBackgroundJobClient> _backgroundJobs = new();

    private DrivingEventService CreateService() => new(
        _eventRepo.Object,
        _tripRepo.Object,
        _scoringService.Object,
        _notificationService.Object,
        _userRepo.Object,
        _publisher.Object,
        _logger.Object,
        backgroundJobs: _backgroundJobs.Object);

    [Fact]
    public async Task Create_ValidEvent_SavesAndPublishes()
    {
        var startedAt = DateTime.UtcNow.AddMinutes(-10);
        var trip = new Trip
        {
            Id = 20,
            DriverId = 10,
            Driver = new DriverUser { Id = 10, FullName = "Ahmad" },
            StartedAt = startedAt,
            Status = TripStatus.InProgress
        };

        _tripRepo.Setup(r => r.GetByIdWithDriverAsync(20)).ReturnsAsync(trip);
        _eventRepo.Setup(r => r.CreateAsync(It.IsAny<DrivingEvent>()))
            .ReturnsAsync((DrivingEvent ev) => { ev.Id = 77; return ev; });

        var dto = new CreateDrivingEventDto(
            EventType.Speeding, SeverityLevel.High, 120, 31.95, 35.91, DateTime.UtcNow);

        var result = await CreateService().CreateAsync(20, 10, dto);

        Assert.Equal(77, result.Id);
        Assert.True(result.IsHighSeverity);
        Assert.Equal(EventReviewStatus.New, result.ReviewStatus);
        _publisher.Verify(p => p.PublishNewEventAsync(It.Is<DrivingEventResponseDto>(e => e.Id == 77)), Times.Once);
    }

    [Fact]
    public async Task Create_TripNotFound_ThrowsNotFound()
    {
        _tripRepo.Setup(r => r.GetByIdWithDriverAsync(404)).ReturnsAsync((Trip?)null);

        var dto = new CreateDrivingEventDto(
            EventType.Speeding, SeverityLevel.Low, 80, 31.95, 35.91, DateTime.UtcNow);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            CreateService().CreateAsync(404, 10, dto));
    }

    [Fact]
    public async Task Create_DifferentDriver_ThrowsForbidden()
    {
        _tripRepo.Setup(r => r.GetByIdWithDriverAsync(20))
            .ReturnsAsync(new Trip { Id = 20, DriverId = 10, Status = TripStatus.InProgress, StartedAt = DateTime.UtcNow });

        var dto = new CreateDrivingEventDto(
            EventType.HarshBraking, SeverityLevel.Medium, 60, 31.95, 35.91, DateTime.UtcNow);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            CreateService().CreateAsync(20, 99, dto));
    }

    [Fact]
    public async Task Create_CompletedTrip_ThrowsConflict()
    {
        _tripRepo.Setup(r => r.GetByIdWithDriverAsync(20))
            .ReturnsAsync(new Trip { Id = 20, DriverId = 10, Status = TripStatus.Completed, StartedAt = DateTime.UtcNow });

        var dto = new CreateDrivingEventDto(
            EventType.SharpTurn, SeverityLevel.Low, 40, 31.95, 35.91, DateTime.UtcNow);

        await Assert.ThrowsAsync<ConflictException>(() =>
            CreateService().CreateAsync(20, 10, dto));
    }

    [Fact]
    public async Task Create_EventBeforeTripStart_ThrowsArgumentException()
    {
        var startedAt = DateTime.UtcNow;
        _tripRepo.Setup(r => r.GetByIdWithDriverAsync(20))
            .ReturnsAsync(new Trip { Id = 20, DriverId = 10, Status = TripStatus.InProgress, StartedAt = startedAt });

        var dto = new CreateDrivingEventDto(
            EventType.PhoneUse, SeverityLevel.High, 50, 31.95, 35.91, startedAt.AddMinutes(-15));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            CreateService().CreateAsync(20, 10, dto));
    }

    [Fact]
    public async Task Dismiss_QueuesTripAndDriverRecalculation()
    {
        var trip = new Trip
        {
            Id = 20,
            DriverId = 10,
            Driver = new DriverUser { Id = 10, FullName = "Ahmad" }
        };
        var drivingEvent = new DrivingEvent
        {
            Id = 77,
            TripId = 20,
            Trip = trip,
            ReviewStatus = EventReviewStatus.Disputed
        };
        _eventRepo.Setup(r => r.GetWithTripAsync(77)).ReturnsAsync(drivingEvent);
        _backgroundJobs.Setup(j => j.Create(It.IsAny<Job>(), It.IsAny<IState>()))
            .Returns("recalculation-job-123");

        await CreateService().DismissAsync(77, 5, new DismissEventDto("Confirmed false positive."));

        _scoringService.Verify(s => s.RecalculateTripAndDriverAsync(20), Times.Never);
        _backgroundJobs.Verify(j => j.Create(
            It.Is<Job>(job => job.Type == typeof(IScoringService)),
            It.Is<IState>(state => state.Name == EnqueuedState.StateName)), Times.Once);
    }
}