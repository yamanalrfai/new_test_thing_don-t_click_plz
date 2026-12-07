using System.Security.Claims;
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
public class TripsController(ITripService tripService , IScoringService scoreService) : ControllerBase
{
    /// <summary>
    /// Starts a new trip for the authenticated driver (Driver only).
    /// </summary>
    [HttpPost("start")]
    [Authorize(Roles = "Driver")]
    public async Task<ActionResult<TripResponseDto>> StartTrip([FromBody] StartTripDto dto)
    {
        var driverId = GetCurrentUserId();
        var result = await tripService.StartTripAsync(driverId, dto);
        return CreatedAtAction(nameof(GetTripById), new { id = result.Id }, result);
    }

    /// <summary>
    /// Ends an in-progress trip and computes its score (Driver only).
    /// </summary>
    [HttpPost("{id:int}/end")]
    [Authorize(Roles = "Driver")]
    public async Task<ActionResult<TripResponseDto>> EndTrip(int id, [FromBody] EndTripDto dto)
    {
        var driverId = GetCurrentUserId();
        var result = await tripService.EndTripAsync(id, driverId, dto);
        return Ok(result);
    }

    /// <summary>
    /// Gets a paginated list of all trips (Admin and SafetyManager only).
    /// </summary>
    [HttpGet]
    [Authorize(Roles = "Admin,SafetyManager")]
    public async Task<ActionResult<PagedResultDto<TripResponseDto>>> GetAllTrips([FromQuery] TripFilterDto filter)
    {
        var result = await tripService.GetTripsAsync(filter, GetCurrentUserId(), GetCurrentUserRole());
        return Ok(result);
    }

    /// <summary>
    /// Gets the authenticated driver's own trips (Driver only).
    /// </summary>
    [HttpGet("my-trips")]
    [Authorize(Roles = "Driver")]
    public async Task<ActionResult<PagedResultDto<TripResponseDto>>> GetMyTrips([FromQuery] TripFilterDto filter)
    {
        var driverId = GetCurrentUserId();
        var effectiveFilter = filter with { DriverId = driverId };
        var result = await tripService.GetTripsAsync(effectiveFilter, driverId, "Driver");
        return Ok(result);
    }

    /// <summary>
    /// Gets the details and events of a single trip by ID.
    /// Drivers can only view their own trips. Admin and SafetyManager can view any trip.
    /// </summary>
    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin,SafetyManager,Driver")]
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
    [Authorize(Roles = "Admin,SafetyManager,Driver")]
    public async Task<ActionResult<List<TripEventItemDto>>> GetTripEvents(int id)
    {
        var result = await tripService.GetTripEventsAsync(id, GetCurrentUserId(), GetCurrentUserRole());
        return Ok(result);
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

    private string GetCurrentUserRole()
    {
        return User.FindFirst(ClaimTypes.Role)?.Value
               ?? User.FindFirst("role")?.Value
               ?? string.Empty;
    }

    [HttpGet("{tripId:int}/trip-score")]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.SafetyManger)]
    public async Task<ActionResult<decimal>> CalculateTripScoreAsync([FromRoute] int tripId)
    {
      if (tripId < 1)
            throw new ArgumentOutOfRangeException(nameof(tripId) , "Enter valid number");

      var tripScore = await scoreService.CalculateTripScoreAsync(tripId);
      return Ok(tripScore);
    }
}
