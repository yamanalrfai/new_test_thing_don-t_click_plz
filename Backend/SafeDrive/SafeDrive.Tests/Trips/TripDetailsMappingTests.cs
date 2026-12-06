using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Mappings;
using DriverUser = SafeDrive.Core.Entities.User.User;

namespace SafeDrive.Tests.Trips;

public class TripDetailsMappingTests
{
    [Fact]
    public void ToDetailsDto_MapsTripDriverAndVehicleFields()
    {
        var trip = CreateTrip();

        var dto = trip.ToDetailsDto();

        Assert.Equal(trip.Id, dto.Id);
        Assert.Equal(trip.DriverId, dto.DriverId);
        Assert.Equal("Test Driver", dto.DriverName);
        Assert.Equal(trip.VehicleId, dto.VehicleId);
        Assert.Equal("AB-1234", dto.VehiclePlate);
        Assert.Equal("Test Model", dto.VehicleModel);
        Assert.Equal(trip.StartedAt, dto.StartedAt);
        Assert.Equal(trip.EndedAt, dto.EndedAt);
        Assert.Equal(12.5m, dto.DistanceKm);
        Assert.Equal(85m, dto.Score);
        Assert.Equal(TripStatus.Completed, dto.Status);
    }

    [Fact]
    public void ToDetailsDto_MapsDrivingEventPropertiesIncludingGps()
    {
        var trip = CreateTrip();
        var occurredAt = new DateTime(2026, 12, 1, 9, 5, 0, DateTimeKind.Utc);
        trip.DrivingEvents.Add(new DrivingEvent
        {
            Id = 101,
            TripId = trip.Id,
            Trip = trip,
            Type = EventType.Speeding,
            Severity = SeverityLevel.High,
            SpeedKmh = 125.5,
            Latitude = 31.9539,
            Longitude = 35.9106,
            OccurredAt = occurredAt,
            ReviewStatus = EventReviewStatus.New
        });

        var dto = trip.ToDetailsDto();
        var ev = Assert.Single(dto.Events);

        Assert.Equal(101, ev.Id);
        Assert.Equal(EventType.Speeding, ev.Type);
        Assert.Equal(SeverityLevel.High, ev.Severity);
        Assert.Equal(125.5, ev.SpeedKmh);
        Assert.Equal(31.9539, ev.Latitude);
        Assert.Equal(35.9106, ev.Longitude);
        Assert.Equal(occurredAt, ev.OccurredAt);
        Assert.Equal(EventReviewStatus.New, ev.ReviewStatus);
    }

    [Fact]
    public void ToDetailsDto_WithMultipleEvents_IncludesEveryEvent()
    {
        var trip = CreateTrip();
        trip.DrivingEvents.Add(CreateEvent(trip, 101, EventType.Speeding));
        trip.DrivingEvents.Add(CreateEvent(trip, 102, EventType.PhoneUse));

        var dto = trip.ToDetailsDto();

        Assert.Equal(2, dto.Events.Count);
        Assert.Contains(dto.Events, e => e.Id == 101 && e.Type == EventType.Speeding);
        Assert.Contains(dto.Events, e => e.Id == 102 && e.Type == EventType.PhoneUse);
    }

    [Fact]
    public void ToDetailsDto_WithoutEvents_ReturnsEmptyList()
    {
        var trip = CreateTrip();

        var dto = trip.ToDetailsDto();

        Assert.NotNull(dto.Events);
        Assert.Empty(dto.Events);
    }

    [Fact]
    public void ToDetailsDto_InProgressTrip_PreservesNullEndedAt()
    {
        var trip = CreateTrip();
        trip.Status = TripStatus.InProgress;
        trip.EndedAt = null;

        var dto = trip.ToDetailsDto();

        Assert.Equal(TripStatus.InProgress, dto.Status);
        Assert.Null(dto.EndedAt);
    }

    [Fact]
    public void ToTripEventDto_MapsReviewStatus()
    {
        var trip = CreateTrip();
        var drivingEvent = CreateEvent(trip, 105, EventType.HarshBraking);
        drivingEvent.ReviewStatus = EventReviewStatus.Dismissed;

        var dto = drivingEvent.ToTripEventDto();

        Assert.Equal(105, dto.Id);
        Assert.Equal(EventType.HarshBraking, dto.Type);
        Assert.Equal(EventReviewStatus.Dismissed, dto.ReviewStatus);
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
        StartedAt = new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc),
        EndedAt = new DateTime(2026, 12, 1, 9, 30, 0, DateTimeKind.Utc),
        DistanceKm = 12.5m,
        Score = 85m,
        Status = TripStatus.Completed
    };

    private static DrivingEvent CreateEvent(Trip trip, int id, EventType type) => new()
    {
        Id = id,
        TripId = trip.Id,
        Trip = trip,
        Type = type,
        Severity = SeverityLevel.Low,
        SpeedKmh = 70,
        Latitude = 31.9539,
        Longitude = 35.9106,
        OccurredAt = new DateTime(2026, 12, 1, 9, 5, 0, DateTimeKind.Utc),
        ReviewStatus = EventReviewStatus.New
    };
}
