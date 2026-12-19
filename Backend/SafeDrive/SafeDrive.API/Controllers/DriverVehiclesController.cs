
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.DTOs.Vehicles;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Service;

namespace SafeDrive.API.Controllers;

[ApiController]
[Route("api/vehicles")]
[Authorize(Roles = UserRoles.Driver)]
public class DriverVehiclesController(
    IVehicleService vehicleService) : ControllerBase
{
    /// <summary>
    /// Returns active vehicles that drivers can select
    /// when starting a trip.
    /// </summary>
    [HttpGet("available")]
    public async Task<ActionResult<PagedResultDto<VehicleResponseDto>>>
        GetAvailableVehicles(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 100)
    {
        var filter = new VehicleFilterDto(
            SearchTerm: null,
            Type: null,
            IsActive: true,
            SortBy: "PlateNumber",
            SortDirection: "asc",
            PageNumber: pageNumber,
            PageSize: pageSize
        );

        var result = await vehicleService.GetVehiclesAsync(filter);

        return Ok(result);
    }
}
