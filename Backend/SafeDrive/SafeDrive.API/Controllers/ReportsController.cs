using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeDrive.Core.DTOs.Reports;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Service;

namespace SafeDrive.API.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize(Roles = UserRoles.Admin + "," + UserRoles.SafetyManger + "," + UserRoles.Driver)]
public class ReportsController(
    IReportService reportService,
    IValidator<DriverScorecardFilterDto> filterValidator) : ControllerBase
{
    [HttpGet("drivers/{driverId:int}/scorecard")]
    public async Task<IActionResult> GetScorecard(
        int driverId,
        [FromQuery] DateTime fromDate,
        [FromQuery] DateTime toDate)
    {
        var filter = new DriverScorecardFilterDto(fromDate, toDate);
        var validation = await filterValidator.ValidateAsync(filter);
        if (!validation.IsValid)
            return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));

        EnsureCanAccessDriver(driverId);

        var result = await reportService.GetDriverScorecardAsync(
            driverId,
            fromDate,
            toDate);

        return Ok(result);
    }

    [HttpGet("drivers/{driverId:int}/scorecard/pdf")]
    public async Task<IActionResult> ExportPdf(
        int driverId,
        [FromQuery] DateTime fromDate,
        [FromQuery] DateTime toDate)
    {
        var filter = new DriverScorecardFilterDto(fromDate, toDate);
        var validation = await filterValidator.ValidateAsync(filter);
        if (!validation.IsValid)
            return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));

        EnsureCanAccessDriver(driverId);

        var bytes = await reportService.ExportPdfAsync(driverId, fromDate, toDate);
        return File(bytes, "application/pdf", $"driver-{driverId}-scorecard-{fromDate:yyyyMMdd}-{toDate:yyyyMMdd}.pdf");
    }

    [HttpGet("drivers/{driverId:int}/scorecard/excel")]
    public async Task<IActionResult> ExportExcel(
        int driverId,
        [FromQuery] DateTime fromDate,
        [FromQuery] DateTime toDate)
    {
        var filter = new DriverScorecardFilterDto(fromDate, toDate);
        var validation = await filterValidator.ValidateAsync(filter);
        if (!validation.IsValid)
            return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));

        EnsureCanAccessDriver(driverId);

        var bytes = await reportService.ExportExcelAsync(driverId, fromDate, toDate);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"driver-{driverId}-scorecard-{fromDate:yyyyMMdd}-{toDate:yyyyMMdd}.xlsx");
    }

    private void EnsureCanAccessDriver(int driverId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(driverId);

        var role = User.FindFirst(ClaimTypes.Role)?.Value
                   ?? User.FindFirst("role")?.Value
                   ?? string.Empty;

        if (string.Equals(role, UserRoles.Admin, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(role, UserRoles.SafetyManger, StringComparison.OrdinalIgnoreCase))
            return;

        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? User.FindFirst("sub")?.Value
                    ?? User.FindFirst("id")?.Value;

        if (!int.TryParse(claim, out var userId))
            throw new UnauthorizedAccessException("User identifier is missing or invalid in token.");

        if (userId != driverId)
            throw new ForbiddenException("Drivers can only export their own scorecard.");
    }
}
