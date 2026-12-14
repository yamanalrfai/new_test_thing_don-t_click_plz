using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.DTOs.Reports;

public record DriverScorecardReportDto(
    int DriverId,
    string DriverName,
    DateTime FromDate,
    DateTime ToDate,
    decimal? Score,
    string RiskLevel,
    decimal TotalDistanceKm,
    List<ReportTripDto> Trips,
    List<ReportEventSummaryDto> EventsByType,
    List<ReportCoachingSessionDto> CoachingSessions
);
