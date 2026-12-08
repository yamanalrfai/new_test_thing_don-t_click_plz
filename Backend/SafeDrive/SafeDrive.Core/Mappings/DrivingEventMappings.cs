using SafeDrive.Core.DTOs.DrivingEvents;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;

namespace SafeDrive.Core.Mappings;

public static class DrivingEventMappings
{
    public static DrivingEventResponseDto ToResponseDto(this DrivingEvent ev, Trip trip) => new(
        ev.Id,
        ev.TripId,
        trip.DriverId,
        trip.Driver?.FullName ?? string.Empty,
        ev.Type,
        ev.Severity,
        ev.Severity == SeverityLevel.High,
        ev.SpeedKmh,
        ev.Latitude,
        ev.Longitude,
        ev.OccurredAt,
        ev.ReviewStatus
    );
}