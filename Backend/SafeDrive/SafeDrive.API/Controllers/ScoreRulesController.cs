using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeDrive.Core.DTOs.ScoreRulesDTOs;
using SafeDrive.Core.Service;

namespace SafeDrive.API.Controllers;

[ApiController]
[Route("api/score-rules")]
[Authorize]
public class ScoreRulesController : ControllerBase
{
    
    [HttpGet]
    public Task<IActionResult> GetAll()
        => throw new NotImplementedException();

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public Task<IActionResult> Update(int id, [FromBody]UpdateScoreRuleDto dto)
        => throw new NotImplementedException();
}