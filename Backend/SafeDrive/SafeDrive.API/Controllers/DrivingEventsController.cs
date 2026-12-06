using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeDrive.Core.DTOs.DrivingEvents;
using SafeDrive.Core.DTOs.ScoreRulesDTOs;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using System.Security.Claims;

namespace SafeDrive.API.Controllers
{
    [ApiController]

    [Route("api/[controller]")]
    public class DrivingEventsController(IDrivingEventService service) : ControllerBase
    {


        [HttpPost]
        [Authorize(Roles = "Driver,Simulator")]
        public Task<IActionResult> Create(int tripId, [FromBody] CreateDrivingEventDto dto)
            => throw new NotImplementedException();


        [HttpGet]
        [Authorize(Roles = "Admin,SafetyManager")]
        public Task<IActionResult> GetFiltered([FromQuery] DrivingEventFilterDto filter)
            => throw new NotImplementedException();


        [HttpGet("trip/{tripId:int}")]
        public Task<IActionResult> GetByTrip(int tripId)
            => throw new NotImplementedException();

        [HttpGet("trip/drivingevent/{tripId:int}")]
        public async Task<ActionResult<List<DrivingEventResponseDto>>> GetEventBytripId(int tripId)
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                        ?? User.FindFirst("sub")?.Value
                        ?? User.FindFirst("id")?.Value;

            if (!int.TryParse(claim, out var currentUserId))
                throw new UnauthorizedAccessException(
                    "User identifier is missing or invalid in token.");

            var role = User.FindFirst(ClaimTypes.Role)?.Value
                       ?? User.FindFirst("role")?.Value
                       ?? string.Empty;
            var canViewAll = role is "Admin" or "SafetyManager";

            return Ok(await service.GetByTripIdAsync(tripId, currentUserId, canViewAll));
        }


        

    }


}