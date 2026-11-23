using SafeDrive.Core.Enums;

namespace SafeDrive.Core.DTOs.Scoring;

public record DriverScoreResponseDto(
    int DriverId,
    string DriverName,
    decimal? Score,
    RiskLevel RiskLevel,
    int TripsCount,
    double TotalDistanceKm
);
