using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SafeDrive.API.MissionControl;
using SafeDrive.Core.Entities.User;
using SafeDrive.Simulator.MissionControl;

namespace SafeDrive.API.Controllers;

[ApiController]
[Route("api/driver-simulations")]
[Authorize(Roles = UserRoles.Driver)]
public sealed class DriverSimulationsController(
    IOptions<MissionControlOptions> options
) : ControllerBase
{
    [HttpGet("scenarios")]
    public ActionResult<string[]> GetScenarios()
    {
        if (!options.Value.Enabled)
            return Ok(Array.Empty<string>());

        return Ok(Enum.GetNames<DrivingScenario>());
    }
}