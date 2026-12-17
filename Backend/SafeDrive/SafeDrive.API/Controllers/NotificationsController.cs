using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using SafeDrive.Core.Service;
using SafeDrive.Infra.Service;

namespace SafeDrive.API.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize]
public class NotificationsController (INotificationService notificationService): ControllerBase
{

    /// <summary>
    /// =
    /// </summary>
 
   [HttpGet]
public async Task<IActionResult> GetMine([FromQuery] bool unreadOnly = false)
{
    var userId = GetCurrentUserId();
    var notifications = await notificationService.GetMineAsync(userId, unreadOnly);
    return Ok(notifications);
}

    private int GetCurrentUserId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);


    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount()
{
    var count = await notificationService.GetUnreadCountAsync(GetCurrentUserId());
    return Ok(new {count});

}    [HttpPut("{id:int}/read")]
    public async Task<IActionResult> MarkAsRead(int id)
    {
        await notificationService.MarkAsReadAsync(id , GetCurrentUserId());
        return NoContent();
    } 
    
    
///    /// 

[HttpPost("{id:int}/read-all")]
public async Task<IActionResult> MarkAllAsRead()
{
    await notificationService.MarkAllAsReadAsync(GetCurrentUserId());
    return NoContent();
}
}
