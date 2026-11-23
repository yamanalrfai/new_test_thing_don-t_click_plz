namespace SafeDrive.Core.DTOs.Scoring;

public record ScoreStatisticsDto(
    decimal AverageScore,
    decimal HighestScore,
    decimal LowestScore,
    int LowRiskCount,
    int MediumRiskCount,
    int HighRiskCount,
    int NoDataCount
);
