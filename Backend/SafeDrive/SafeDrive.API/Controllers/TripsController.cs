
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
    IScoringService scoreService,
    IValidator<StartTripDto> startValidator,
    IValidator<EndTripDto> endValidator,
    IValidator<TripFilterDto> filterValidator) : ControllerBase
{
    [HttpPost("start")]
    [Authorize(Roles = UserRoles.Driver)]
    public async Task<ActionResult<TripResponseDto>> StartTrip(
        [FromBody] StartTripDto dto)
    {
        var validation = await startValidator.ValidateAsync(dto);

        if (!validation.IsValid)
            return ValidationProblem(
                new ValidationProblemDetails(validation.ToDictionary()));

        var result = await tripService.StartTripAsync(
            GetCurrentUserId(), dto);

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
        var validation = await endValidator.ValidateAsync(dto);

        if (!validation.IsValid)
            return ValidationProblem(
                new ValidationProblemDetails(validation.ToDictionary()));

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
        var validation = await filterValidator.ValidateAsync(filter);

        if (!validation.IsValid)
            return ValidationProblem(
                new ValidationProblemDetails(validation.ToDictionary()));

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
        var validation = await filterValidator.ValidateAsync(filter);

        if (!validation.IsValid)
            return ValidationProblem(
                new ValidationProblemDetails(validation.ToDictionary()));

        var driverId = GetCurrentUserId();

        var effectiveFilter = filter with
        {
            DriverId = driverId
        };

        var result = await tripService.GetTripsAsync(
            effectiveFilter,
            driverId,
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
        if (tripId < 1)
            throw new ArgumentOutOfRangeException(
                nameof(tripId),
                "Enter valid number");

        var tripScore = await scoreService.CalculateTripScoreAsync(tripId);

        return Ok(tripScore);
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
