using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeDrive.Core.DTOs.Coaching;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Service;

namespace SafeDrive.API.Controllers;

[ApiController]
[Route("api/coaching")]
[Authorize]
public class CoachingController(ICoachingService coachingService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = "SafetyManager,Admin")]
    public async Task<IActionResult> Schedule([FromBody] ScheduleCoachingDto dto)
    {
        try
        {
            var result = await coachingService.ScheduleAsync(GetCurrentUserId(), dto);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (ArgumentException exception) { return BadRequest(new { message = exception.Message }); }
        catch (NotFoundException exception) { return NotFound(new { message = exception.Message }); }
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var canViewAll = IsManager();
        var result = await coachingService.GetByIdAsync(id, GetCurrentUserId(), canViewAll);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet]
    [Authorize(Roles = "SafetyManager,Admin")]
    public async Task<IActionResult> GetAll() => Ok(await coachingService.GetAllAsync());

    [HttpGet("my-sessions")]
    [Authorize(Roles = "Driver")]
    public async Task<IActionResult> GetMySessions() =>
        Ok(await coachingService.GetByDriverIdAsync(GetCurrentUserId()));

    [HttpPatch("{id:int}/reschedule")]
    [Authorize(Roles = "SafetyManager,Admin")]
    public Task<IActionResult> Reschedule(int id, [FromBody] RescheduleCoachingDto dto) =>
        RunManagerAction(() => coachingService.RescheduleAsync(id, dto));

    [HttpPatch("{id:int}/complete")]
    [Authorize(Roles = "SafetyManager,Admin")]
    public Task<IActionResult> Complete(int id, [FromBody] CompleteCoachingDto dto) =>
        RunManagerAction(() => coachingService.CompleteAsync(id, dto));

    [HttpPatch("{id:int}/missed")]
    [Authorize(Roles = "SafetyManager,Admin")]
    public Task<IActionResult> MarkMissed(int id) =>
        RunManagerAction(() => coachingService.MarkMissedAsync(id));

    private async Task<IActionResult> RunManagerAction(Func<Task<CoachingResponseDto>> action)
    {
        try { return Ok(await action()); }
        catch (ArgumentException exception) { return BadRequest(new { message = exception.Message }); }
        catch (NotFoundException exception) { return NotFound(new { message = exception.Message }); }
    }

    private int GetCurrentUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? User.FindFirst("sub")?.Value
                    ?? User.FindFirst("id")?.Value;
        if (int.TryParse(claim, out var id)) return id;
        throw new UnauthorizedAccessException("User identifier is missing or invalid in token.");
    }

    private bool IsManager() => User.IsInRole("Admin") || User.IsInRole("SafetyManager");
}
