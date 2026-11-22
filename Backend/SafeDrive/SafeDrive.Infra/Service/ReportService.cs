using SafeDrive.Core.DTOs.Reports;
using SafeDrive.Core.Service;
using SafeDrive.Infra.Data;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Infra.Service;

public class ReportService (AppDbContext db): IReportService
{
    public Task<DriverScorecardReportDto> GetDriverScorecardAsync(
        int driverId,
        DateTime fromDate,
        DateTime toDate)
    {
        throw new NotImplementedException();
    }

    public Task<byte[]> ExportPdfAsync(
        int driverId,
        DateTime fromDate,
        DateTime toDate)
    {
        throw new NotImplementedException();
    }

    public Task<byte[]> ExportExcelAsync(
        int driverId,
        DateTime fromDate,
        DateTime toDate)
    {
        throw new NotImplementedException();
    }
}
