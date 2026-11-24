using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeDrive.Core.DTOs.DrivingEvents;
using SafeDrive.Core.Entities;

namespace SafeDrive.API.Controllers
{   
     [ApiController]

    [Route("api/[controller]")]
    public class DrivingEventsController () : ControllerBase
    {
       
       
        
[HttpPost]
    [Authorize(Roles = "Driver,Simulator")]
    public Task<IActionResult> Create(int tripId, [FromBody] CreateDrivingEventDto dto)
        => throw new NotImplementedException();

    [HttpGet]
    [Authorize(Roles = "Admin,SafetyManager")]
    public Task<IActionResult> GetFiltered([FromQuery] DrivingEventFilterDto filter)
        => throw new NotImplementedException();

    [HttpGet("trip/{tripId:int}")]
    public Task<IActionResult> GetByTrip(int tripId)
        => throw new NotImplementedException();


  
}



}