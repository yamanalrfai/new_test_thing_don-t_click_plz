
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
    IValidator<CreateDrivingEventDto> createValidator)
    : ControllerBase
{
    // Create Driving Event
    [HttpPost]
    [Authorize(Roles = UserRoles.Driver)]
    public async Task<ActionResult<DrivingEventResponseDto>> Create(
        [FromQuery] int tripId,
        [FromBody] CreateDrivingEventDto dto)
    {
        if (tripId <= 0)
            return BadRequest(new
            {
                message = "tripId must be greater than 0."
            });

        var validation = await createValidator.ValidateAsync(dto);

        if (!validation.IsValid)
            return ValidationProblem(
                new ValidationProblemDetails(validation.ToDictionary()));

        var created = await eventService.CreateAsync(
            tripId,
            GetCurrentUserId(),
            dto);

        return StatusCode(StatusCodes.Status201Created, created);
    }

    // Get Filtered Events
    [HttpGet]
    [Authorize(Roles = "Admin,SafetyManager")]
    public Task<IActionResult> GetFiltered(
        [FromQuery] DrivingEventFilterDto filter)
        => throw new NotImplementedException();

    // Get Events by Trip
    [HttpGet("trip/{tripId:int}")]
    [Authorize(Roles = "Admin,SafetyManager,Driver")]
    public async Task<ActionResult<List<DrivingEventResponseDto>>> GetByTrip(
        int tripId)
    {
        return Ok(await eventService.GetByTripIdAsync(
            tripId,
            GetCurrentUserId(),
            CanViewAllEvents()));
    }

    // Preserve Existing Trip Events Endpoint
    [HttpGet("trip/drivingevent/{tripId:int}")]
    [Authorize(Roles = "Admin,SafetyManager,Driver")]
    public async Task<ActionResult<List<DrivingEventResponseDto>>> GetEventBytripId(
        int tripId)
    {
        return Ok(await eventService.GetByTripIdAsync(
            tripId,
            GetCurrentUserId(),
            CanViewAllEvents()));
    }

    // Dispute Driving Event
    [HttpPost("{eventId:int}/dispute")]
    [Authorize(Roles = UserRoles.Driver)]
    public async Task<IActionResult> Dispute(
        int eventId,
        [FromBody] DisputeEventDto dto)
    {
        try
        {
            return Ok(await disputeService.DisputeAsync(
                eventId,
                GetCurrentUserId(),
                dto));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new
            {
                message = exception.Message
            });
        }
        catch (NotFoundException exception)
        {
            return NotFound(new
            {
                message = exception.Message
            });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    // Get Disputed Events
    [HttpGet("disputes")]
    [Authorize(Roles = "Admin,SafetyManager")]
    public async Task<IActionResult> GetDisputedEvents()
    {
        return Ok(await disputeService.GetDisputedEventsAsync());
    }

    // Check Viewer Permissions
    private bool CanViewAllEvents()
    {
        return User.IsInRole("Admin")
            || User.IsInRole("SafetyManager");
    }

    // Get Authenticated User ID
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
}
