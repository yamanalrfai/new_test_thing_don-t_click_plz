using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeDrive.Core.DTOs.Badges;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Service;

namespace SafeDrive.API.Controllers;

[ApiController]
[Route("api/badges")]
[Authorize]
public class BadgesController(IBadgeService badgeService) : ControllerBase
{
    /// <summary>
    /// Lists all available badge definitions in SafeDrive.
    /// </summary>
    [HttpGet]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.SafetyManger + "," + UserRoles.Driver)]
    public async Task<ActionResult<IReadOnlyList<BadgeResponseDto>>> GetAllBadges()
        => Ok(await badgeService.GetAllBadgesAsync());

    /// <summary>
    /// Gets the badges earned by the currently authenticated driver.
    /// </summary>
    [HttpGet("my-badges")]
    [Authorize(Roles = UserRoles.Driver)]
    public async Task<ActionResult<IReadOnlyList<DriverBadgeResponseDto>>> GetMyBadges()
        => Ok(await badgeService.GetMyBadgesAsync(GetCurrentUserId()));

    /// <summary>
    /// Gets the badges earned by a specific driver.
    /// Admins and Safety Managers can query any driver; Drivers can only query their own ID.
    /// </summary>
    [HttpGet("drivers/{driverId:int}")]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.SafetyManger + "," + UserRoles.Driver)]
    public async Task<ActionResult<IReadOnlyList<DriverBadgeResponseDto>>> GetDriverBadges(int driverId)
    {
        if (driverId <= 0)
            throw new ArgumentOutOfRangeException(nameof(driverId), "Driver ID must be greater than 0.");

        var currentUserId = GetCurrentUserId();
        var currentUserRole = GetCurrentUserRole();

        if (string.Equals(currentUserRole, UserRoles.Driver, StringComparison.OrdinalIgnoreCase) &&
            currentUserId != driverId)
        {
            throw new ForbiddenException("You can only view your own badges.");
        }

        var badges = await badgeService.GetDriverBadgesAsync(
            driverId,
            currentUserId,
            currentUserRole);

        return Ok(badges);
    }

    private int GetCurrentUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? User.FindFirst("sub")?.Value
                    ?? User.FindFirst("id")?.Value;

        if (int.TryParse(claim, out var id) && id > 0)
            return id;

        throw new UnauthorizedAccessException(
            "User identifier is missing or invalid in token.");
    }

    private string GetCurrentUserRole()
    {
        return User.FindFirst(ClaimTypes.Role)?.Value
               ?? User.FindFirst("role")?.Value
               ?? string.Empty;
    }
}
