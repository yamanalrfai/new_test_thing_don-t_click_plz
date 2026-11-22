using SafeDrive.Core.DTOs.Reports;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.Service;

public interface IReportService
{
    Task<DriverScorecardReportDto> GetDriverScorecardAsync(
        int driverId,
        DateTime fromDate,
        DateTime toDate);

    Task<byte[]> ExportPdfAsync(
        int driverId,
        DateTime fromDate,
        DateTime toDate);

    Task<byte[]> ExportExcelAsync(
        int driverId,
        DateTime fromDate,
        DateTime toDate);
}
