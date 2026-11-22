using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.DTOs.Reports;

public record ReportTripDto(
    int TripId,
    DateTime StartedAt,
    DateTime? EndedAt,
    decimal DistanceKm,
    decimal Score
);