using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeDrive.Core.DTOs.ScoreRulesDTOs;
using SafeDrive.Core.Service;
using System.Security.Claims;

namespace SafeDrive.API.Controllers;

[ApiController]
[Route("api/score-rules")]
[Authorize(Roles = "Admin")]
public class ScoreRulesController (IScoreRuleService service): ControllerBase
{
    
    /// <summary>
    /// Gets all score rules.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<ScoreRuleResponseDto>>> GetAll()
        => Ok(await service.GetAllAsync());

    /// <summary>
    /// Gets a score rule by its ID.
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ScoreRuleResponseDto>> GetById(int id)
        => Ok(await service.GetByIdAsync(id));

    /// <summary>
    /// Creates a new score rule. This endpoint is restricted to administrators.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ScoreRuleResponseDto>> CreateScoreRule([FromBody] CreateScoreRuleDto dto)
    {
        var created = await service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }


    /// <summary>
    /// Updates the penalty points and active status of a score rule. This endpoint is restricted to administrators.
    /// </summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ScoreRuleResponseDto>> UpdateScoreRule(int id,[FromBody] UpdateScoreRuleDto dto)
        => Ok(await service.UpdateAsync(id, dto));


    /// <summary>
    /// Deletes a score rule by its ID. This endpoint is restricted to administrators.
    /// </summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteScoreRule(int id)
    {
        await service.DeleteAsync(id);
        return NoContent();
    }
    [HttpGet("trip/scoreRole/acitve")]
    public async Task<ActionResult<List<ScoreRuleResponseDto>>> GetActiveScoreRuleByEventTypeAsync()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? User.FindFirst("sub")?.Value
                    ?? User.FindFirst("id")?.Value;

        if (!int.TryParse(claim, out var currentUserId))
            throw new UnauthorizedAccessException(
                "User identifier is missing or invalid in token.");

        return await service.GetActiveScoreRuleByTripIdAsync(currentUserId);

    }
}
