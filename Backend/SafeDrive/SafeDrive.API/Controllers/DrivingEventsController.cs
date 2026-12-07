using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeDrive.Core.DTOs.DrivingEvents;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Service;
using System.Security.Claims;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Service;

namespace SafeDrive.API.Controllers
{   
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class DrivingEventsController (IDrivingEventDisputeService disputeService) : ControllerBase
namespace SafeDrive.API.Controllers;

[ApiController]
[Route("api/driving-events")]
[Authorize] // class-level: GetByTrip was previously open to anonymous users
public class DrivingEventsController(
    IDrivingEventService eventService,
    IValidator<CreateDrivingEventDto> createValidator) : ControllerBase
{
    /// <summary>
    /// Receives a driving event from the simulator for the driver's own in-progress trip (Driver only).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = UserRoles.Driver)]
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

    [HttpGet]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.SafetyManger)]
    public Task<IActionResult> GetFiltered([FromQuery] DrivingEventFilterDto filter)
        => throw new NotImplementedException();

    [HttpGet("trip/{tripId:int}")]
    public Task<IActionResult> GetByTrip(int tripId)
        => throw new NotImplementedException();

    private int GetCurrentUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? User.FindFirst("sub")?.Value
                    ?? User.FindFirst("id")?.Value;

    [HttpPost("{eventId:int}/dispute")]
    [Authorize(Roles = "Driver")]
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
        if (int.TryParse(claim, out var id)) return id;
        throw new UnauthorizedAccessException("User identifier is missing or invalid in token.");
    }
  
}



}
        if (int.TryParse(claim, out var id))
            return id;

        throw new UnauthorizedAccessException("User identifier is missing or invalid in token.");
    }
}