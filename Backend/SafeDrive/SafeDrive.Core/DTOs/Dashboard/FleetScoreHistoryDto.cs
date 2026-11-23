using System;
using System.Collections.Generic;
using System.Text;


namespace SafeDrive.Core.DTOs.Dashboard;

public record FleetScoreHistoryDto(
    DateTime WeekStart,
    decimal AverageScore
);

