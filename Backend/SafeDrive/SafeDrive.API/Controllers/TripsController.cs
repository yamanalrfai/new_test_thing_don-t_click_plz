using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.DTOs.Trips;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Service;

namespace SafeDrive.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TripsController(
    ITripService tripService,
    IValidator<StartTripDto> startTripValidator,
    IValidator<EndTripDto> endTripValidator,
    IValidator<TripFilterDto> filterValidator) : ControllerBase
{
    /// <summary>
    /// Starts a new trip for the authenticated driver (Driver only).
    /// </summary>
    [HttpPost("start")]
    [Authorize(Roles = UserRoles.Driver)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TripResponseDto>> StartTrip([FromBody] StartTripDto dto)
    {
        var invalid = await CheckAsync(startTripValidator, dto);
        if (invalid is not null) return invalid;

        var result = await tripService.StartTripAsync(GetCurrentUserId(), dto);
        return CreatedAtAction(nameof(GetTripById), new { id = result.Id }, result);
    }

    /// <summary>
    /// Ends the driver's own in-progress trip and triggers score recalculation (Driver only).
    /// </summary>
    [HttpPost("{id:int}/end")]
    [Authorize(Roles = UserRoles.Driver)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TripResponseDto>> EndTrip(int id, [FromBody] EndTripDto dto)
    {
        var invalid = await CheckAsync(endTripValidator, dto);
        if (invalid is not null) return invalid;

        var result = await tripService.EndTripAsync(id, GetCurrentUserId(), dto);
        return Ok(result);
    }

    /// <summary>
    /// Gets a paginated, filtered and sorted list of all trips (Admin and SafetyManager only).
    /// </summary>
    [HttpGet]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.SafetyManger)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResultDto<TripResponseDto>>> GetAllTrips([FromQuery] TripFilterDto filter)
    {
        var invalid = await CheckAsync(filterValidator, filter);
        if (invalid is not null) return invalid;

        var result = await tripService.GetTripsAsync(filter, GetCurrentUserId(), GetCurrentUserRole());
        return Ok(result);
    }

    /// <summary>
    /// Gets the authenticated driver's own trips (Driver only).
    /// </summary>
    [HttpGet("my-trips")]
    [Authorize(Roles = UserRoles.Driver)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResultDto<TripResponseDto>>> GetMyTrips([FromQuery] TripFilterDto filter)
    {
        var driverId = GetCurrentUserId();
        var effectiveFilter = filter with { DriverId = driverId };

        var invalid = await CheckAsync(filterValidator, effectiveFilter);
        if (invalid is not null) return invalid;

        var result = await tripService.GetTripsAsync(effectiveFilter, driverId, UserRoles.Driver);
        return Ok(result);
    }


    /// <summary>
    /// Gets the details and events of a single trip by ID.
    /// Drivers can only view their own trips. Admin and SafetyManager can view any trip.
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<TripDetailsDto>> GetTripById(int id)
    {
        var result = await tripService.GetTripDetailsAsync(id, GetCurrentUserId(), GetCurrentUserRole());
        return Ok(result);
    }

    /// <summary>
    /// Gets the list of driving events recorded during a specific trip.
    /// Drivers can only view events for their own trips. Admin and SafetyManager can view any.
    /// </summary>
    [HttpGet("{id:int}/events")]
    public async Task<ActionResult<List<TripEventItemDto>>> GetTripEvents(int id)
    {
        var result = await tripService.GetTripEventsAsync(id, GetCurrentUserId(), GetCurrentUserRole());
        return Ok(result);
    }

    // ---------------- helpers ----------------

    private async Task<ActionResult?> CheckAsync<T>(IValidator<T> validator, T dto)
    {
        var result = await validator.ValidateAsync(dto);
        return result.IsValid
            ? null
            : ValidationProblem(new ValidationProblemDetails(result.ToDictionary()));
    }

    private int GetCurrentUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? User.FindFirst("sub")?.Value
                    ?? User.FindFirst("id")?.Value;

        if (int.TryParse(claim, out var id))
            return id;

        throw new UnauthorizedAccessException("User identifier is missing or invalid in token.");
    }

    private string GetCurrentUserRole() =>
        User.FindFirst(ClaimTypes.Role)?.Value
        ?? User.FindFirst("role")?.Value
        ?? string.Empty;
}