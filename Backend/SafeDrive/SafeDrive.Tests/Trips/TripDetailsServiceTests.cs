using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using Moq;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using SafeDrive.Infra.Service;
using DriverUser = SafeDrive.Core.Entities.User.User;

namespace SafeDrive.Tests.Trips;

public class TripDetailsServiceTests
{
    private readonly Mock<ITripRepository> _tripRepo = new();
    private readonly Mock<IVehicleRepository> _vehicleRepo = new();
    private readonly Mock<IScoringService> _scoringService = new();

    private TripService CreateService() =>
        new(_tripRepo.Object, _vehicleRepo.Object, _scoringService.Object);

    [Fact]
    public async Task GetTripDetails_DriverOwnTrip_ReturnsAllDetailsAndOrderedEvents()
    {
        var trip = CreateTrip();
        var later = DateTime.UtcNow.AddMinutes(-5);
        var earlier = DateTime.UtcNow.AddMinutes(-20);
        trip.DrivingEvents.Add(CreateEvent(2, later));
        trip.DrivingEvents.Add(CreateEvent(1, earlier));

        _tripRepo.Setup(r => r.GetByIdWithDetailsAsync(42))
            .ReturnsAsync(trip);

        var result = await CreateService()
            .GetTripDetailsAsync(42, 9, "Driver");

        Assert.Equal(42, result.Id);
        Assert.Equal(9, result.DriverId);
        Assert.Equal("Test Driver", result.DriverName);
        Assert.Equal(5, result.VehicleId);
        Assert.Equal("AB-1234", result.VehiclePlate);
        Assert.Equal("Test Model", result.VehicleModel);
        Assert.Equal(85m, result.Score);
        Assert.Equal(12.5m, result.DistanceKm);
        Assert.Equal(TripStatus.Completed, result.Status);
        Assert.Equal(new[] { 1, 2 }, result.Events.Select(e => e.Id).ToArray());
        Assert.Equal(31.9539, result.Events[0].Latitude);
        Assert.Equal(35.9106, result.Events[0].Longitude);
    }

    [Fact]
    public async Task GetTripDetails_DriverOtherTrip_ThrowsUnauthorizedAccess()
    {
        _tripRepo.Setup(r => r.GetByIdWithDetailsAsync(42))
            .ReturnsAsync(CreateTrip());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            CreateService().GetTripDetailsAsync(42, 99, "Driver"));
    }

    [Theory]
    [InlineData("Admin")]
    [InlineData("SafetyManager")]
    public async Task GetTripDetails_ManagerRoles_CanSeeOtherDriverTrip(string role)
    {
        _tripRepo.Setup(r => r.GetByIdWithDetailsAsync(42))
            .ReturnsAsync(CreateTrip());

        var result = await CreateService()
            .GetTripDetailsAsync(42, 99, role);

        Assert.Equal(42, result.Id);
        Assert.Equal(9, result.DriverId);
    }

    [Fact]
    public async Task GetTripDetails_TripNotFound_ThrowsNotFound()
    {
        _tripRepo.Setup(r => r.GetByIdWithDetailsAsync(404))
            .ReturnsAsync((Trip?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            CreateService().GetTripDetailsAsync(404, 9, "Driver"));
    }

    [Fact]
    public async Task GetTripDetails_WithoutEvents_ReturnsEmptyEvents()
    {
        _tripRepo.Setup(r => r.GetByIdWithDetailsAsync(42))
            .ReturnsAsync(CreateTrip());

        var result = await CreateService()
            .GetTripDetailsAsync(42, 9, "Driver");

        Assert.Empty(result.Events);
    }

    [Fact]
    public async Task GetTripEvents_OwnTrip_ReturnsEventsInTimeOrder()
    {
        var trip = CreateTrip();
        trip.DrivingEvents.Add(CreateEvent(20, DateTime.UtcNow.AddMinutes(-5)));
        trip.DrivingEvents.Add(CreateEvent(10, DateTime.UtcNow.AddMinutes(-15)));
        _tripRepo.Setup(r => r.GetByIdWithDetailsAsync(42))
            .ReturnsAsync(trip);

        var events = await CreateService()
            .GetTripEventsAsync(42, 9, "Driver");

        Assert.Equal(new[] { 10, 20 }, events.Select(e => e.Id).ToArray());
    }

    [Fact]
    public async Task GetTripEvents_DriverOtherTrip_ThrowsUnauthorizedAccess()
    {
        _tripRepo.Setup(r => r.GetByIdWithDetailsAsync(42))
            .ReturnsAsync(CreateTrip());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            CreateService().GetTripEventsAsync(42, 99, "Driver"));
    }

    [Fact]
    public async Task GetTripEvents_TripNotFound_ThrowsNotFound()
    {
        _tripRepo.Setup(r => r.GetByIdWithDetailsAsync(404))
            .ReturnsAsync((Trip?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            CreateService().GetTripEventsAsync(404, 9, "Driver"));
    }

    private static Trip CreateTrip() => new()
    {
        Id = 42,
        DriverId = 9,
        Driver = new DriverUser { Id = 9, FullName = "Test Driver" },
        VehicleId = 5,
        Vehicle = new Vehicle
        {
            Id = 5,
            PlateNumber = "AB-1234",
            Model = "Test Model"
        },
        StartedAt = DateTime.UtcNow.AddHours(-2),
        EndedAt = DateTime.UtcNow.AddHours(-1),
        DistanceKm = 12.5m,
        Score = 85m,
        Status = TripStatus.Completed
    };

    private static DrivingEvent CreateEvent(int id, DateTime at) => new()
    {
        Id = id,
        TripId = 42,
        Type = EventType.Speeding,
        Severity = SeverityLevel.High,
        SpeedKmh = 110,
        Latitude = 31.9539,
        Longitude = 35.9106,
        OccurredAt = at,
        ReviewStatus = EventReviewStatus.New
    };
}