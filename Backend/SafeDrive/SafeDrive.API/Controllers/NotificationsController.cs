using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SafeDrive.API.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize]
public class NotificationsController : ControllerBase
{
    [HttpGet("me")]
    public Task<IActionResult> GetMine()
        => throw new NotImplementedException();

    [HttpGet("unread-count")]
    public Task<IActionResult> GetUnreadCount()
        => throw new NotImplementedException();

    [HttpPut("{id:int}/read")]
    public Task<IActionResult> MarkAsRead(int id)
        => throw new NotImplementedException();
}