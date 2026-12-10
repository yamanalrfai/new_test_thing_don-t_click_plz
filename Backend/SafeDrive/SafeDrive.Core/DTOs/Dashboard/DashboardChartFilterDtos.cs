using SafeDrive.Core.Enums;

namespace SafeDrive.Core.DTOs.Dashboard;

public record FleetScoreHistoryFilterDto(
    int Weeks = 8,
    DateTime? FromDate = null,
    DateTime? ToDate = null
);

public record EventsByTypeFilterDto(
    int Days = 30,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    int? DriverId = null,
    SeverityLevel? Severity = null,
    bool IncludeDismissed = false
);

public record DriverWeeklyHistoryFilterDto(
    int Weeks = 8,
    DateTime? FromDate = null,
    DateTime? ToDate = null
);
