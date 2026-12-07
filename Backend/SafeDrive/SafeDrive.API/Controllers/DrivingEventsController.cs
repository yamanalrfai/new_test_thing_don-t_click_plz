using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeDrive.Core.DTOs.DrivingEvents;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Service;

namespace SafeDrive.API.Controllers;

[ApiController]
[Route("api/driving-events")]
[Authorize]
public class DrivingEventsController(
    IDrivingEventService eventService,
    IDrivingEventDisputeService disputeService,
    IValidator<CreateDrivingEventDto> createValidator) : ControllerBase
{
    /// <summary>
    /// Receives a driving event from the simulator for the driver's own in-progress trip (Driver only).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = UserRoles.Driver)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DrivingEventResponseDto>> Create(
        [FromQuery] int tripId,
        [FromBody] CreateDrivingEventDto dto)
    {
        if (tripId <= 0)
            return BadRequest(new { message = "tripId must be greater than 0." });

        var validation = await createValidator.ValidateAsync(dto);
        if (!validation.IsValid)
            return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));

        var created = await eventService.CreateAsync(tripId, GetCurrentUserId(), dto);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPost("{eventId:int}/dispute")]
    [Authorize(Roles = UserRoles.Driver)]
    public async Task<IActionResult> Dispute(int eventId, [FromBody] DisputeEventDto dto)
    {
        try
        {
            return Ok(await disputeService.DisputeAsync(eventId, GetCurrentUserId(), dto));
        }
        catch (ArgumentException exception) { return BadRequest(new { message = exception.Message }); }
        catch (NotFoundException exception) { return NotFound(new { message = exception.Message }); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpGet("disputes")]
    [Authorize(Roles = "Admin,SafetyManager")]
    public async Task<IActionResult> GetDisputedEvents() =>
        Ok(await disputeService.GetDisputedEventsAsync());

    private int GetCurrentUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? User.FindFirst("sub")?.Value
                    ?? User.FindFirst("id")?.Value;

        if (int.TryParse(claim, out var id))
            return id;

        throw new UnauthorizedAccessException("User identifier is missing or invalid in token.");
    }
}