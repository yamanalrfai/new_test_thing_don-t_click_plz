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
    /// Uploads or replaces a vehicle image (Admin only).
    /// </summary>
    [HttpPost("{id:int}/upload-image")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(3 * 1024 * 1024)]
    public async Task<IActionResult> UploadVehicleImage(
        int id, IFormFile? file)
    {
        using var stream = file?.OpenReadStream();

        var dto = new UploadVehicleImageDto(
            stream,
            file?.FileName,
            file?.Length ?? 0);

        var photoUrl = await vehicleService.UploadVehicleImageAsync(
            id, dto);

        return Ok(new { PhotoUrl = photoUrl });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateVehicle(
    int id, [FromBody] UpdateVehicleDto dto)
    {
        await vehicleService.UpdateVehicleAsync(id, dto);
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
