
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
    IDrivingEventDisputeService disputeService)
    : ControllerBase
{
    // Create Driving Event
    [HttpPost]
    [Authorize(Roles = UserRoles.Driver)]
    public async Task<ActionResult<DrivingEventResponseDto>> Create(
        [FromQuery] int tripId,
        [FromBody] CreateDrivingEventDto dto)
    {
        var created = await eventService.CreateAsync(
            tripId,
            GetCurrentUserId(),
            dto);

        return StatusCode(StatusCodes.Status201Created, created);
    }

    // Get Filtered Events
    [HttpGet]
    [Authorize(Roles = "Admin,SafetyManager")]
    public async Task<IActionResult> GetFiltered(
     [FromQuery] DrivingEventFilterDto filter)
    {
        return Ok(await eventService.GetFilteredAsync(filter));
    }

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
        return Ok(await disputeService.DisputeAsync(
            eventId, GetCurrentUserId(), dto));
    }

    // Get Disputed Events
    [HttpGet("disputes")]
    [Authorize(Roles = "Admin,SafetyManager")]
    public async Task<IActionResult> GetDisputedEvents()
    {
        return Ok(await disputeService.GetDisputedEventsAsync());
    }

    // Accept a Dispute Review (the event stays in the driver's score)
    [HttpPost("{eventId:int}/accept")]
    [Authorize(Roles = "Admin,SafetyManager")]
    public async Task<ActionResult<DrivingEventResponseDto>> Accept(int eventId)
    {
        return Ok(await eventService.AcceptAsync(eventId, GetCurrentUserId()));
    }

    // Dismiss a Disputed Event (the event is removed from the driver's score)
    [HttpPost("{eventId:int}/dismiss")]
    [Authorize(Roles = "Admin,SafetyManager")]
    public async Task<ActionResult<DrivingEventResponseDto>> Dismiss(
        int eventId,
        [FromBody] DismissEventDto dto)
    {
        return Ok(await eventService.DismissAsync(eventId, GetCurrentUserId(), dto));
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

    [HttpPost("{eventId:int}/review")]
    [Authorize(Roles = "Admin,SafetyManager")]
    public async Task<ActionResult<DrivingEventResponseDto>>
    MarkReviewed(int eventId)
    {
        var result = await eventService.MarkReviewedAsync(
            eventId, GetCurrentUserId());

        return Ok(result);
    }
}
