using Moq;
using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.DTOs.Trips;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using SafeDrive.Infra.Service;
using Xunit;
using DriverUser = SafeDrive.Core.Entities.User.User;

namespace SafeDrive.Tests.Trips;

public class TripLifecycleServiceTests
{
    private readonly Mock<ITripRepository> _tripRepo = new();
    private readonly Mock<IVehicleRepository> _vehicleRepo = new();
    private readonly Mock<IScoringService> _scoringService = new();

    private TripService CreateService() =>
        new(_tripRepo.Object, _vehicleRepo.Object, _scoringService.Object);


    [Fact]
    public async Task StartTrip_ValidRequest_CreatesInProgressTrip()
    {
        _tripRepo.Setup(r => r.GetActiveTripByDriverIdAsync(10))
            .ReturnsAsync((Trip?)null);
        _vehicleRepo.Setup(r => r.GetByIdAsync(5))
            .ReturnsAsync(new Vehicle { Id = 5, PlateNumber = "12-3456", Model = "Toyota", IsActive = true });
        _tripRepo.Setup(r => r.AddAsync(It.IsAny<Trip>()))
            .ReturnsAsync((Trip t) => { t.Id = 100; return t; });
        _tripRepo.Setup(r => r.GetByIdWithDetailsAsync(100))
            .ReturnsAsync(new Trip
            {
                Id = 100,
                DriverId = 10,
                Driver = new DriverUser { Id = 10, FullName = "Ahmad" },
                VehicleId = 5,
                Vehicle = new Vehicle { Id = 5, PlateNumber = "12-3456", Model = "Toyota" },
                Status = TripStatus.InProgress,
                Score = 100m
            });

        var result = await CreateService().StartTripAsync(10, new StartTripDto(5));

        Assert.Equal(100, result.Id);
        Assert.Equal(TripStatus.InProgress, result.Status);
        Assert.Equal(100m, result.Score);
    }

    [Fact]
    public async Task StartTrip_DriverAlreadyHasActiveTrip_ThrowsConflict()
    {
        _tripRepo.Setup(r => r.GetActiveTripByDriverIdAsync(10))
            .ReturnsAsync(new Trip { Id = 1, DriverId = 10, Status = TripStatus.InProgress });

        await Assert.ThrowsAsync<ConflictException>(() =>
            CreateService().StartTripAsync(10, new StartTripDto(5)));
    }

    [Fact]
    public async Task StartTrip_VehicleNotFound_ThrowsNotFound()
    {
        _tripRepo.Setup(r => r.GetActiveTripByDriverIdAsync(10))
            .ReturnsAsync((Trip?)null);
        _vehicleRepo.Setup(r => r.GetByIdAsync(99))
            .ReturnsAsync((Vehicle?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            CreateService().StartTripAsync(10, new StartTripDto(99)));
    }

    [Fact]
    public async Task StartTrip_InactiveVehicle_ThrowsArgumentException()
    {
        _tripRepo.Setup(r => r.GetActiveTripByDriverIdAsync(10))
            .ReturnsAsync((Trip?)null);
        _vehicleRepo.Setup(r => r.GetByIdAsync(5))
            .ReturnsAsync(new Vehicle { Id = 5, IsActive = false });

        await Assert.ThrowsAsync<ArgumentException>(() =>
            CreateService().StartTripAsync(10, new StartTripDto(5)));
    }


    [Fact]
    public async Task EndTrip_ValidRequest_CompletesTripCalculatesScoreAndRecalculatesDriver()
    {
        var trip = new Trip
        {
            Id = 50,
            DriverId = 10,
            Driver = new DriverUser { Id = 10, FullName = "Ahmad" },
            VehicleId = 5,
            Vehicle = new Vehicle { Id = 5, PlateNumber = "12-3456", Model = "Toyota" },
            Status = TripStatus.InProgress,
            DrivingEvents =
            [
                new DrivingEvent { Type = EventType.Speeding, Severity = SeverityLevel.High, ReviewStatus = EventReviewStatus.New },      // 5 * 3 = 15
                new DrivingEvent { Type = EventType.PhoneUse, Severity = SeverityLevel.Medium, ReviewStatus = EventReviewStatus.Dismissed } // ignored
            ]
        };

        _tripRepo.Setup(r => r.GetByIdWithDetailsAsync(50)).ReturnsAsync(trip);
        _tripRepo.Setup(r => r.GetActivePenaltyMapAsync()).ReturnsAsync(new Dictionary<EventType, decimal>
        {
            [EventType.Speeding] = 5m,
            [EventType.PhoneUse] = 10m
        });
        _scoringService
     .Setup(s => s.RecalculateTripAndDriverAsync(50))
     .Callback(() => trip.Score = 85m)
     .Returns(Task.CompletedTask);

        var result = await CreateService().EndTripAsync(50, 10, new EndTripDto(25.5m));

        Assert.Equal(TripStatus.Completed, result.Status);
        Assert.Equal(25.5m, result.DistanceKm);
        Assert.Equal(85m, result.Score);
        Assert.NotNull(result.EndedAt);
        _tripRepo.Verify(r => r.UpdateAsync(trip), Times.Once);
        _scoringService.Verify(s => s.RecalculateTripAndDriverAsync(50), Times.Once);
    }

    [Fact]
    public async Task EndTrip_DifferentDriver_ThrowsForbidden()
    {
        _tripRepo.Setup(r => r.GetByIdWithDetailsAsync(50))
            .ReturnsAsync(new Trip { Id = 50, DriverId = 10, Status = TripStatus.InProgress });

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            CreateService().EndTripAsync(50, 99, new EndTripDto(10m)));
    }

    [Fact]
    public async Task EndTrip_AlreadyCompleted_ThrowsConflict()
    {
        _tripRepo.Setup(r => r.GetByIdWithDetailsAsync(50))
            .ReturnsAsync(new Trip { Id = 50, DriverId = 10, Status = TripStatus.Completed });

        await Assert.ThrowsAsync<ConflictException>(() =>
            CreateService().EndTripAsync(50, 10, new EndTripDto(10m)));
    }


    [Fact]
    public async Task GetTrips_DriverRole_ForcesOwnDriverIdFilter()
    {
        TripFilterDto? captured = null;
        _tripRepo.Setup(r => r.GetPagedAsync(It.IsAny<TripFilterDto>()))
            .Callback<TripFilterDto>(f => captured = f)
            .ReturnsAsync(new PagedResultDto<Trip>([], 0, 1, 10));

        var filter = new TripFilterDto(DriverId: 999, null, null, null, null, null, null);
        await CreateService().GetTripsAsync(filter, currentUserId: 10, currentUserRole: "Driver");

        Assert.NotNull(captured);
        Assert.Equal(10, captured!.DriverId);
    }

    [Fact]
    public async Task GetTrips_AdminRole_KeepsRequestedDriverIdFilter()
    {
        TripFilterDto? captured = null;
        _tripRepo.Setup(r => r.GetPagedAsync(It.IsAny<TripFilterDto>()))
            .Callback<TripFilterDto>(f => captured = f)
            .ReturnsAsync(new PagedResultDto<Trip>([], 0, 1, 10));

        var filter = new TripFilterDto(DriverId: 999, null, null, null, null, null, null);
        await CreateService().GetTripsAsync(filter, currentUserId: 1, currentUserRole: "Admin");

        Assert.NotNull(captured);
        Assert.Equal(999, captured!.DriverId);
    }
}