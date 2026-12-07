
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.DTOs.User;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums.User;
using SafeDrive.Core.Service;
using SafeDrive.Core.Storage;
using System.Security.Claims;

namespace SafeDrive.API.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public class UserController(
    IUserService userService,
    IImageService images) : ControllerBase
{
    /// <summary>
    /// Creates a new user account (Admin only).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = UserRoles.Admin)]
    public async Task<ActionResult<UserResponseDto>> CreateUser(
        [FromBody] CreateUserRequestDto dto)
    {
        var created = await userService.AddUserAsync(dto);

        return CreatedAtAction(
            nameof(GetUserById),
            new { id = created.id },
            created);
    }

    /// <summary>
    /// Gets a filtered, sorted and paginated list of users.
    /// Admin only.
    /// </summary>
    [HttpGet]
    [Authorize(Roles = UserRoles.Admin)]
    public async Task<ActionResult<List<UserResponseDto>>> GetUsers(
         [FromQuery] string? search, [FromQuery] int? roleId,
        [FromQuery] bool? isActive, [FromQuery] string? sortBy,
        [FromQuery] bool descending = false, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        return Ok(await userService.GetAllUsersAsync(
            search, roleId, isActive, sortBy, descending, page, pageSize));
    }

    /// <summary>
    /// Gets a user by ID (Admin only).
    /// </summary>
    [HttpGet("{id:int}")]
    [Authorize(Roles = UserRoles.Admin)]
    public async Task<ActionResult<UserResponseDto>> GetUserById(
        int id)
    {
        var user = await userService.GetUserByIdAsync(id);

        if (user is null)
            return NotFound();

        return Ok(user);
    }

    /// <summary>
    /// Gets a paginated, filtered and sorted list of drivers.
    /// Admin and Safety Manager only.
    /// </summary>
    [HttpGet("drivers")]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.SafetyManger)]
    public async Task<ActionResult<PagedResultDto<DriverResponseDto>>> GetDrivers(
        [FromQuery] DriverFilterDto filter)
    {
        var drivers = await userService.GetPagedDriversAsync(filter);

        return Ok(drivers);
    }

    /// <summary>
    /// Changes a user's role (Admin only).
    /// </summary>
    [HttpPatch("{id:int}/role")]
    [Authorize(Roles = UserRoles.Admin)]
    public async Task<ActionResult<UserResponseDto>> ChangeRole(
        int id,
        [FromBody] ChangeUserRoleDto dto)
    {
        if (id != dto.userId)
            return BadRequest(new
            {
                message = "User ID mismatch."
            });

        var updated = await userService.ChangUserRole( id, dto.role);

        return Ok(updated);
    }

    /// <summary>
    /// Deactivates a user account (Admin only).
    /// </summary>
    [HttpPatch("{id:int}/deactivate")]
    [Authorize(Roles = UserRoles.Admin)]
    public async Task<ActionResult<UserResponseDto>> DeactivateUser(
        int id)
    {
        if (id == GetCurrentUserId())
            return BadRequest(new
            {
                message = "You cannot deactivate your own account."
            });

        var updated = await userService.ChangeUserStatus(id, (int)UserStatus.Deactive);

        return Ok(updated);
    }

    /// <summary>
    /// Activates a user account (Admin only).
    /// </summary>
    [HttpPatch("{id:int}/activate")]
    [Authorize(Roles = UserRoles.Admin)]
    public async Task<ActionResult<UserResponseDto>> ActivateUser(int id)
    {
        var updated = await userService.ChangeUserStatus(
            id, (int)UserStatus.Active);

        return Ok(updated);
    }

    /// <summary>
    /// Uploads a user profile image (Admin only).
    /// </summary>
    [HttpPost("upload-image")]
    [Authorize(Roles = UserRoles.Admin)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadImage(
        IFormFile file)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new
            {
                message = "Please select an image."
            });

        await using var stream = file.OpenReadStream();

        var url = await images.SaveUserImageAsync(
            stream,
            file.FileName,
            file.Length);

        return Ok(new { imageUrl = url });
    }

    /// <summary>
    /// Gets the authenticated user's ID from JWT claims.
    /// </summary>
    private int GetCurrentUserId()
    {
        var claim = User.FindFirst(
            ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value
            ?? User.FindFirst("id")?.Value;

        if (int.TryParse(claim, out var userId))
            return userId;

        throw new UnauthorizedAccessException(
            "User identifier is missing or invalid in token.");
    }
}
