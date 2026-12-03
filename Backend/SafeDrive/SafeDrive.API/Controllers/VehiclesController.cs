using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.DTOs.Vehicles;
using SafeDrive.Core.Service;

namespace SafeDrive.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class VehiclesController(IVehicleService vehicleService) : ControllerBase
{
    /// <summary>
    /// Gets a paginated, filtered, and sorted list of vehicles.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<PagedResultDto<VehicleResponseDto>>> GetVehicles([FromQuery] VehicleFilterDto filter)
    {
        var result = await vehicleService.GetVehiclesAsync(filter);
        return Ok(result);
    }

    /// <summary>
    /// Gets a single vehicle by its ID.
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<VehicleResponseDto>> GetVehicleById(int id)
    {
        var vehicle = await vehicleService.GetVehicleByIdAsync(id);
        return Ok(vehicle);
    }

    /// <summary>
    /// Creates a new vehicle (Admin only).
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<VehicleResponseDto>> CreateVehicle([FromBody] CreateVehicleDto dto)
    {
        var created = await vehicleService.CreateVehicleAsync(dto);
        return CreatedAtAction(nameof(GetVehicleById), new { id = created.Id }, created);
    }

    /// <summary>
    /// Updates an existing vehicle (Admin only).
    /// </summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateVehicle(int id, [FromBody] UpdateVehicleDto dto)
    {
        await vehicleService.UpdateVehicleAsync(id, dto);
        return NoContent();
    }

    /// <summary>
    /// Updates a vehicle photo URL (Admin only).
    /// </summary>
    [HttpPatch("{id:int}/photo")]
    public async Task<IActionResult> UpdateVehiclePhoto(int id, [FromBody] string photoUrl)
    {
        await vehicleService.UpdateVehiclePhotoAsync(id, photoUrl);
        return NoContent();
    }

    /// <summary>
    /// Deletes a vehicle by ID (Admin only).
    /// </summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteVehicle(int id)
    {
        await vehicleService.DeleteVehicleAsync(id);
        return NoContent();
    }

    /// <summary>
    /// Deactivates a vehicle while preserving its trip history.
    /// Admin only.
    /// </summary>
    [HttpPatch("{id:int}/deactivate")]
    public async Task<IActionResult> DeactivateVehicle(int id)
    {
        await vehicleService.DeactivateVehicleAsync(id);

        return NoContent();
    }

}
