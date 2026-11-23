
using SafeDrive.Core.DTOs.Scoring;
using SafeDrive.Core.Enums;

namespace SafeDrive.Core.DTOs.Dashboard;

public record DriverScorecardDto(
    int DriverId,
    string DriverName,
    decimal? CurrentScore,
    RiskLevel RiskLevel,
    List<DriverScoreHistoryDto> WeeklyScores,
    List<EventsByTypeDto> EventsByType
);
