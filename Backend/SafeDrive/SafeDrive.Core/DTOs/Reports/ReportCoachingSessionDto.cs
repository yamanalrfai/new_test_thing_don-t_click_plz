using SafeDrive.Core.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.DTOs.Reports;

public record ReportCoachingSessionDto(
    int Id,
    DateTime ScheduledAt,
    string Topic,
    CoachingStatus Status,
    string? Notes
);
