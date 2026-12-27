using SafeDrive.Core.Enums;

namespace SafeDrive.Core.DTOs.Trips;

public record StartTripDto(
    int VehicleId,
    string? Scenario = null
);
public record EndTripDto(decimal DistanceKm);

public record TripFilterDto(
    int? DriverId,
    int? VehicleId,
    DateTime? FromDate,
    DateTime? ToDate,
    decimal? MinScore,
    decimal? MaxScore,
    TripStatus? Status,
    string? SortBy = "StartedAt",
    string? SortDirection = "desc",
    int PageNumber = 1,
    int PageSize = 10
);

public record TripResponseDto(
    int Id,
    int DriverId,
    string DriverName,
    int VehicleId,
    string VehiclePlate,
    string VehicleModel,
    DateTime StartedAt,
    DateTime? EndedAt,
    decimal DistanceKm,
    decimal Score,
    TripStatus Status
);

public record TripEventItemDto(
    int Id,
    EventType Type,
    SeverityLevel Severity,
    double SpeedKmh,
    double Latitude,
    double Longitude,
    DateTime OccurredAt,
    EventReviewStatus ReviewStatus
);

public record TripDetailsDto(
    int Id,
    int DriverId,
    string DriverName,
    int VehicleId,
    string VehiclePlate,
    string VehicleModel,
    DateTime StartedAt,
    DateTime? EndedAt,
    decimal DistanceKm,
    decimal Score,
    TripStatus Status,
    List<TripEventItemDto> Events
);

public record TripScoreResponseDto(
    int TripId,
    decimal Score,
    decimal TotalPenalties
);