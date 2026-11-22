using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.DTOs.Reports;

public record ReportEventSummaryDto(
    string EventType,
    int Count
);
