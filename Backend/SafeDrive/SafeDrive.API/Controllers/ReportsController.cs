using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SafeDrive.API.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize]
public class ReportsController : ControllerBase
{
    [HttpGet("drivers/{driverId:int}/scorecard")]
    public Task<IActionResult> GetScorecard(
        int driverId,
        [FromQuery] DateTime fromDate,
        [FromQuery] DateTime toDate)
        => throw new NotImplementedException();

    [HttpGet("drivers/{driverId:int}/scorecard/pdf")]
    public Task<IActionResult> ExportPdf(
        int driverId,
        [FromQuery] DateTime fromDate,
        [FromQuery] DateTime toDate)
        => throw new NotImplementedException();

    [HttpGet("drivers/{driverId:int}/scorecard/excel")]
    public Task<IActionResult> ExportExcel(
        int driverId,
        [FromQuery] DateTime fromDate,
        [FromQuery] DateTime toDate)
        => throw new NotImplementedException();
}