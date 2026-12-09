using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeDrive.Core.DTOs.Dashboard;
using SafeDrive.Core.DTOs.Scoring;
using SafeDrive.Core.Service;

namespace SafeDrive.API.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize]
public class DashboardController(
    IDashboardService dashboardService,
    IValidator<FleetScoreHistoryFilterDto> fleetScoreHistoryValidator,
    IValidator<EventsByTypeFilterDto> eventsByTypeValidator,
    IValidator<DriverWeeklyHistoryFilterDto> driverWeeklyHistoryValidator) : ControllerBase
{
    [HttpGet("admin")]
    [Authorize(Roles = "Admin")]
    public Task<IActionResult> GetAdminDashboard()
        => throw new NotImplementedException();

    [HttpGet("safety-manager")]
    [Authorize(Roles = "SafetyManager")]
    public Task<IActionResult> GetSafetyManagerDashboard()
        => throw new NotImplementedException();

    [HttpGet("driver")]
    [Authorize(Roles = "Driver")]
    public Task<IActionResult> GetDriverDashboard()
        => throw new NotImplementedException();

    /// <summary>
    /// Gets fleet average score per week (default: last 8 weeks).
    /// </summary>
    [HttpGet("fleet-score-history")]
    [Authorize(Roles = "SafetyManager,Admin")]
    public async Task<ActionResult<List<FleetScoreHistoryDto>>> GetFleetScoreHistory(
        [FromQuery] FleetScoreHistoryFilterDto? filter = null)
    {
        var effectiveFilter = filter ?? new FleetScoreHistoryFilterDto();
        var validation = await fleetScoreHistoryValidator.ValidateAsync(effectiveFilter);

        if (!validation.IsValid)
            return ValidationProblem(
                new ValidationProblemDetails(validation.ToDictionary()));

        var result = await dashboardService.GetFleetScoreHistoryAsync(effectiveFilter);
        return Ok(result);
    }

    /// <summary>
    /// Gets driving event counts grouped by type (default: last 30 days, excluding dismissed events).
    /// </summary>
    [HttpGet("events-by-type")]
    [Authorize(Roles = "SafetyManager,Admin")]
    public async Task<ActionResult<List<EventsByTypeDto>>> GetEventsByType(
        [FromQuery] EventsByTypeFilterDto? filter = null)
    {
        var effectiveFilter = filter ?? new EventsByTypeFilterDto();
        var validation = await eventsByTypeValidator.ValidateAsync(effectiveFilter);

        if (!validation.IsValid)
            return ValidationProblem(
                new ValidationProblemDetails(validation.ToDictionary()));

        var result = await dashboardService.GetEventsByTypeAsync(effectiveFilter);
        return Ok(result);
    }

    /// <summary>
    /// Gets weekly score history for a specific driver (default: last 8 weeks).
    /// </summary>
    [HttpGet("drivers/{driverId:int}/weekly-score-history")]
    [Authorize(Roles = "SafetyManager,Admin")]
    public async Task<ActionResult<List<DriverScoreHistoryDto>>> GetDriverWeeklyScoreHistory(
        int driverId,
        [FromQuery] DriverWeeklyHistoryFilterDto? filter = null)
    {
        if (driverId <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(driverId),
                "Driver ID must be greater than 0.");

        var effectiveFilter = filter ?? new DriverWeeklyHistoryFilterDto();
        var validation = await driverWeeklyHistoryValidator.ValidateAsync(effectiveFilter);

        if (!validation.IsValid)
            return ValidationProblem(
                new ValidationProblemDetails(validation.ToDictionary()));

        var result = await dashboardService.GetDriverWeeklyScoreHistoryAsync(
            driverId,
            effectiveFilter);

        return Ok(result);
    }
}
