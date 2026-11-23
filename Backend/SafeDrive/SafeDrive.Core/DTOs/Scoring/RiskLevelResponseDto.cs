using SafeDrive.Core.Enums;

namespace SafeDrive.Core.DTOs.Scoring;

public record RiskLevelResponseDto(
    int DriverId,
    decimal? Score,
    RiskLevel RiskLevel
);
