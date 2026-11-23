namespace SafeDrive.Core.DTOs.Dashboard;

public record SafetyManagerDashboardDto(
    int ActiveDrivers,
    decimal FleetAverageScore,
    int HighRiskDrivers,
    int EventsThisWeek,
    List<FleetScoreHistoryDto> FleetScoreHistory,
    List<EventsByTypeDto> EventsByType
);
