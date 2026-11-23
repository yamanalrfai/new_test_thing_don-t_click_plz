using SafeDrive.Core.Enums;

namespace SafeDrive.Core.DTOs.Scoring;

public record DriverScoreHistoryDto(
    DateTime Date,
    decimal Score,
    RiskLevel RiskLevel
);
