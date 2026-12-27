
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SafeDrive.API.MissionControl;
using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.DTOs.Trips;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Service;
using SafeDrive.Simulator.MissionControl;
using System.Security.Claims;

namespace SafeDrive.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TripsController(
    ITripService tripService,
    DriverSimulationQueue simulationQueue,
    IOptions<MissionControlOptions> missionOptions) : ControllerBase
{
    [HttpPost("start")]
    [Authorize(Roles = UserRoles.Driver)]
    public async Task<ActionResult<TripResponseDto>> StartTrip(
     [FromBody] StartTripDto dto)
    {
        DrivingScenario? selectedScenario = null;

        if (!string.IsNullOrWhiteSpace(dto.Scenario))
        {
            if (!missionOptions.Value.Enabled)
            {
                return Conflict(new
                {
                    Message = "Demo simulation mode is disabled."
                });
            }

            if (!Enum.TryParse<DrivingScenario>(
                    dto.Scenario,
                    true,
                    out var parsedScenario) ||
                !Enum.IsDefined(parsedScenario))
            {
                return BadRequest(new
                {
                    Message = "Invalid simulation scenario.",
                    AvailableScenarios =
                        Enum.GetNames<DrivingScenario>()
                });
            }

            selectedScenario = parsedScenario;
        }

        // Only the authenticated Driver creates the trip.
        var result = await tripService.StartTripAsync(
            GetCurrentUserId(),
            dto);

        if (selectedScenario.HasValue)
        {
            var queued = simulationQueue.Enqueue(
                new DriverSimulationJob(
                    result.Id,
                    GetCurrentUserId(),
                    selectedScenario.Value));

            if (!queued)
            {
                return StatusCode(
                    StatusCodes.Status503ServiceUnavailable,
                    new
                    {
                        Message =
                            "Trip was created, but the simulator could not start.",
                        TripId = result.Id
                    });
            }
        }

        return CreatedAtAction(
            nameof(GetTripById),
            new { id = result.Id },
            result);
    }


    [HttpPost("{id:int}/end")]
    [Authorize(Roles = UserRoles.Driver)]
    public async Task<ActionResult<TripResponseDto>> EndTrip(
        int id,
        [FromBody] EndTripDto dto)
    {

        var result = await tripService.EndTripAsync(
            id,
            GetCurrentUserId(),
            dto);

        return Ok(result);
    }

    [HttpGet]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.SafetyManger)]
    public async Task<ActionResult<PagedResultDto<TripResponseDto>>> GetAllTrips(
        [FromQuery] TripFilterDto filter)
    {

        var result = await tripService.GetTripsAsync(
            filter,
            GetCurrentUserId(),
            GetCurrentUserRole());

        return Ok(result);
    }

    [HttpGet("my-trips")]
    [Authorize(Roles = UserRoles.Driver)]
    public async Task<ActionResult<PagedResultDto<TripResponseDto>>> GetMyTrips(
        [FromQuery] TripFilterDto filter)
    {
        var result = await tripService.GetTripsAsync(
                 filter,
                 GetCurrentUserId(),
                 UserRoles.Driver);

        return Ok(result);
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin,SafetyManager,Driver")]
    public async Task<ActionResult<TripDetailsDto>> GetTripById(int id)
    {
        var result = await tripService.GetTripDetailsAsync(
            id,
            GetCurrentUserId(),
            GetCurrentUserRole());

        return Ok(result);
    }

    [HttpGet("{id:int}/events")]
    [Authorize(Roles = "Admin,SafetyManager,Driver")]
    public async Task<ActionResult<List<TripEventItemDto>>> GetTripEvents(
        int id)
    {
        var result = await tripService.GetTripEventsAsync(
            id,
            GetCurrentUserId(),
            GetCurrentUserRole());

        return Ok(result);
    }

    [HttpGet("{tripId:int}/trip-score")]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.SafetyManger)]
    public async Task<ActionResult<decimal>> CalculateTripScoreAsync(
        [FromRoute] int tripId)
    {
        var trip = await tripService.GetTripDetailsAsync(
            tripId, GetCurrentUserId(), GetCurrentUserRole());
        return Ok(trip.Score);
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
