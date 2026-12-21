
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SafeDrive.API.MissionControl;
using SafeDrive.Core.Entities.User;
using SafeDrive.Simulator.MissionControl;

namespace SafeDrive.API.Controllers;

[ApiController]
[Route("api/simulations")]
[Authorize(Roles = UserRoles.Admin)]
public sealed class SimulationsController(
    MissionControlStore store,
    IOptions<MissionControlOptions> options) : ControllerBase
{
    [HttpGet("scenarios")]
    public IActionResult GetScenarios()
    {
        return Ok(Enum.GetNames<DrivingScenario>());
    }

    [HttpPost]
    public IActionResult Start(
        [FromBody] StartSimulationRequest request)
    {
        if (request.VehicleId <= 0)
        {
            return BadRequest(new
            {
                Message = "VehicleId must be greater than zero."
            });
        }

        var validScenario = Enum.GetNames<DrivingScenario>()
            .Any(name => string.Equals(
                name,
                request.Scenario,
                StringComparison.OrdinalIgnoreCase));

        if (!validScenario ||
            !Enum.TryParse<DrivingScenario>(
                request.Scenario, true, out var scenario))
        {
            return BadRequest(new
            {
                Message = "Invalid simulation scenario.",
                AvailableScenarios = Enum.GetNames<DrivingScenario>()
            });
        }

        var config = options.Value;

        if (!config.Enabled)
        {
            return Conflict(new
            {
                Message = "Mission Control is disabled."
            });
        }

        if (string.IsNullOrWhiteSpace(config.DriverEmail) ||
            string.IsNullOrWhiteSpace(config.DriverPassword))
        {
            return Conflict(new
            {
                Message = "Demo driver credentials are not configured."
            });
        }

        if (!Uri.TryCreate(
                config.ApiBaseUrl,
                UriKind.Absolute,
                out var baseUrl) ||
            !(baseUrl.Scheme == Uri.UriSchemeHttps ||
              (baseUrl.Scheme == Uri.UriSchemeHttp &&
               baseUrl.IsLoopback)))
        {
            return Conflict(new
            {
                Message = "Configure a valid HTTPS API URL."
            });
        }

        if (config.DurationSeconds <= 0 ||
            config.EventCheckIntervalSeconds <= 0 ||
            config.DistanceKm <= 0 ||
            !double.IsFinite(config.StartLatitude) ||
            !double.IsFinite(config.StartLongitude) ||
            config.StartLatitude is < -90 or > 90 ||
            config.StartLongitude is < -180 or > 180)
        {
            return Conflict(new
            {
                Message = "Mission Control settings are invalid."
            });
        }

        if (!store.TryStart(
                scenario,
                request.VehicleId,
                out var simulation))
        {
            return Conflict(new
            {
                Message = "Another simulation is already running or queued."
            });
        }

        return AcceptedAtAction(
            nameof(GetStatus),
            new { id = simulation!.Id },
            simulation);
    }

    [HttpGet("{id:guid}")]
    public IActionResult GetStatus(Guid id)
    {
        var simulation = store.GetStatus(id);

        return simulation is null
            ? NotFound(new { Message = "Simulation not found." })
            : Ok(simulation);
    }

    [HttpPost("{id:guid}/cancel")]
    public IActionResult Cancel(Guid id)
    {
        var result = store.Cancel(id);

        return result switch
        {
            MissionCancelResult.NotFound =>
                NotFound(new
                {
                    Message = "Simulation not found."
                }),

            MissionCancelResult.AlreadyFinished =>
                Conflict(new
                {
                    Message = "Simulation has already finished."
                }),

            _ => AcceptedAtAction(
                nameof(GetStatus),
                new { id },
                store.GetStatus(id))
        };
    }
}
