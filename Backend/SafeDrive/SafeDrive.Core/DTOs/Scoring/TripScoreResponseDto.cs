namespace SafeDrive.Core.DTOs.Scoring;

public record TripScoreResponseDto(
    int TripId,
    decimal Score,
    int TotalPenalties
);
