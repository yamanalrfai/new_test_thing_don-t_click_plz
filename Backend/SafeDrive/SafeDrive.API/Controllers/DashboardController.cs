using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
<<<<<<< HEAD
=======
using SafeDrive.Core.DTOs.Dashboard;
using SafeDrive.Core.DTOs.Scoring;
using SafeDrive.Core.Entities.User;
>>>>>>> origin/main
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
<<<<<<< HEAD
    [ApiController]
    [Route("api/dashboard")]
    [Authorize]
    public class DashboardController(IDashboardService _dashboardService) : ControllerBase
    {
        // FR-25: Admin KPIs
        [HttpGet("admin/kpis")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAdminDashboardKpis()
        {
            var result =
                await _dashboardService.GetDashboardKpisAsync();

            return Ok(result);
        }

        // FR-25: Safety Manager KPIs
        [HttpGet("safety-manager/kpis")]
        [Authorize(Roles = "SafetyManager")]
        public async Task<IActionResult> GetSafetyManagerDashboardKpis()
        {
            var result =
                await _dashboardService.GetDashboardKpisAsync();

            return Ok(result);
        }


        [HttpGet("admin")]
        [Authorize(Roles = "Admin")]
        public Task<IActionResult> GetAdminDashboard()
=======
    [HttpGet("admin")]
    [Authorize(Roles = UserRoles.Admin)]
    public Task<IActionResult> GetAdminDashboard()
>>>>>>> origin/main
        => throw new NotImplementedException();

    [HttpGet("safety-manager")]
    [Authorize(Roles = UserRoles.SafetyManger)]
    public Task<IActionResult> GetSafetyManagerDashboard()
        => throw new NotImplementedException();

    [HttpGet("driver")]
    [Authorize(Roles = UserRoles.Driver)]
    public Task<IActionResult> GetDriverDashboard()
        => throw new NotImplementedException();

    /// <summary>
    /// Gets fleet average score per week (default: last 8 weeks).
    /// Admin and Safety Manager only.
    /// </summary>
    [HttpGet("fleet-score-history")]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.SafetyManger)]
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
    /// Admin and Safety Manager only.
    /// </summary>
    [HttpGet("events-by-type")]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.SafetyManger)]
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
    /// Admin and Safety Manager can query any driver; Drivers can only query their own history.
    /// </summary>
    [HttpGet("drivers/{driverId:int}/weekly-score-history")]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.SafetyManger + "," + UserRoles.Driver)]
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
            GetCurrentUserId(),
            GetCurrentUserRole(),
            effectiveFilter);

        return Ok(result);
    }

    private int GetCurrentUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? User.FindFirst("sub")?.Value
                    ?? User.FindFirst("id")?.Value;

        if (int.TryParse(claim, out var id))
            return id;

        throw new UnauthorizedAccessException(
            "User identifier is missing or invalid in token.");
    }

    private string GetCurrentUserRole()
    {
        return User.FindFirst(ClaimTypes.Role)?.Value
               ?? User.FindFirst("role")?.Value
               ?? string.Empty;
    }
}
