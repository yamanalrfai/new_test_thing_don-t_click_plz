using SafeDrive.Core.DTOs.Trips;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using User = SafeDrive.Core.Entities.User.User;

namespace SafeDrive.Core.Mappings;

public static class TripMappings
{
    public static TripResponseDto ToDto(this Trip trip) => new(
        trip.Id,
        trip.DriverId,
        trip.Driver?.FullName ?? string.Empty,
        trip.VehicleId,
        trip.Vehicle?.PlateNumber ?? string.Empty,
        trip.Vehicle?.Model ?? string.Empty,
        trip.StartedAt,
        trip.EndedAt,
        trip.DistanceKm,
        trip.Score,
        trip.Status
    );

    public static TripEventItemDto ToTripEventDto(this DrivingEvent ev) => new(
        ev.Id,
        ev.Type,
        ev.Severity,
        ev.SpeedKmh,
        ev.Latitude,
        ev.Longitude,
        ev.OccurredAt,
        ev.ReviewStatus
    );

    public static TripDetailsDto ToDetailsDto(this Trip trip) => new(
        trip.Id,
        trip.DriverId,
        trip.Driver?.FullName ?? string.Empty,
        trip.VehicleId,
        trip.Vehicle?.PlateNumber ?? string.Empty,
        trip.Vehicle?.Model ?? string.Empty,
        trip.StartedAt,
        trip.EndedAt,
        trip.DistanceKm,
        trip.Score,
        trip.Status,
        trip.DrivingEvents
       .OrderBy(e => e.OccurredAt)
       .ThenBy(e => e.Id)
       .Select(e => e.ToTripEventDto())
       .ToList()
    );

    public static Trip ToEntity(this StartTripDto dto, int driverId) => new()
    {
        DriverId = driverId,
        VehicleId = dto.VehicleId,
        StartedAt = DateTime.UtcNow,
        Status = TripStatus.InProgress,
        DistanceKm = 0,
        Score = 100
    };
}
