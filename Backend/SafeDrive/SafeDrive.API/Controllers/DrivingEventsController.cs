
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeDrive.Core.DTOs.DrivingEvents;
using SafeDrive.Core.DTOs.ScoreRulesDTOs;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Service;
using System.Security.Claims;

namespace SafeDrive.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class DrivingEventsController(
        IDrivingEventService service,
        IDrivingEventDisputeService disputeService) : ControllerBase
    {
        [HttpPost]
        [Authorize(Roles = "Driver,Simulator")]
        public Task<IActionResult> Create(
            int tripId,
            [FromBody] CreateDrivingEventDto dto)
            => throw new NotImplementedException();


        [HttpGet]
        [Authorize(Roles = "Admin,SafetyManager")]
        public Task<IActionResult> GetFiltered(
            [FromQuery] DrivingEventFilterDto filter)
            => throw new NotImplementedException();


        [HttpGet("trip/{tripId:int}")]
        public Task<IActionResult> GetByTrip(int tripId)
            => throw new NotImplementedException();


        [HttpGet("trip/drivingevent/{tripId:int}")]
        public async Task<ActionResult<List<DrivingEventResponseDto>>> GetEventBytripId(
            int tripId)
        {
            var currentUserId = GetCurrentUserId();

            var role = User.FindFirst(ClaimTypes.Role)?.Value
                       ?? User.FindFirst("role")?.Value
                       ?? string.Empty;

            var canViewAll = role is "Admin" or "SafetyManager";

            return Ok(await service.GetByTripIdAsync(
                tripId, currentUserId, canViewAll));
        }


        [HttpPost("{eventId:int}/dispute")]
        [Authorize(Roles = "Driver")]
        public async Task<IActionResult> Dispute(
            int eventId,
            [FromBody] DisputeEventDto dto)
        {
            try
            {
                return Ok(await disputeService.DisputeAsync(
                    eventId, GetCurrentUserId(), dto));
            }
            catch (ArgumentException exception)
            {
                return BadRequest(new { message = exception.Message });
            }
            catch (NotFoundException exception)
            {
                return NotFound(new { message = exception.Message });
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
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

            throw new UnauthorizedAccessException(
                "User identifier is missing or invalid in token.");
        }
    }
}
