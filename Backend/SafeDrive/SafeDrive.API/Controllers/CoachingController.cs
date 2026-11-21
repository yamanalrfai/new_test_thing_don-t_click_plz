using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeDrive.Core.DTOs.Coaching;

namespace SafeDrive.API.Controllers;

[ApiController]
[Route("api/coaching")]
[Authorize]
public class CoachingController : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = "SafetyManager,Admin")]
    public Task<IActionResult> Schedule(
        [FromBody] ScheduleCoachingDto dto)
        => throw new NotImplementedException();

    [HttpGet("{id:int}")]
    public Task<IActionResult> GetById(int id)
        => throw new NotImplementedException();

    [HttpGet]
    [Authorize(Roles = "SafetyManager,Admin")]
    public Task<IActionResult> GetAll()
        => throw new NotImplementedException();

    [HttpGet("my-sessions")]
    [Authorize(Roles = "Driver")]
    public Task<IActionResult> GetMySessions()
        => throw new NotImplementedException();

    [HttpPut("{id:int}/reschedule")]
    [Authorize(Roles = "SafetyManager,Admin")]
    public Task<IActionResult> Reschedule(
        int id,
        [FromBody] RescheduleCoachingDto dto)
        => throw new NotImplementedException();

    [HttpPut("{id:int}/complete")]
    [Authorize(Roles = "SafetyManager,Admin")]
    public Task<IActionResult> Complete(
        int id,
        [FromBody] CompleteCoachingDto dto)
        => throw new NotImplementedException();

    [HttpPut("{id:int}/missed")]
    [Authorize(Roles = "SafetyManager,Admin")]
    public Task<IActionResult> MarkMissed(int id)
        => throw new NotImplementedException();
}