namespace SafeDrive.Core.DTOs.Scoring;

public sealed record DriverLeaderboardEntryDto(
    int? Rank,
    int DriverId,
    string DriverName,
    decimal? AverageScore,
    int ScoringDays,
    bool HasSufficientData);
