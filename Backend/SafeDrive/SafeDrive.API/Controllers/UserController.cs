using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeDrive.Core.DTOs.User;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums.User;
using SafeDrive.Core.Service;

namespace SafeDrive.API.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public class UserController(
    IUserService userService,
    IValidator<CreateUserRequestDto> createUserValidator) : ControllerBase
{
    /// <summary>
    /// Creates a new user account (Admin only).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = UserRoles.Admin)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<UserResponseDto>> CreateUser([FromBody] CreateUserRequestDto dto)
    {
        var validation = await createUserValidator.ValidateAsync(dto);
        if (!validation.IsValid)
            return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));

        var created = await userService.AddUserAsync(dto);

        var response = await userService.GetUserByIdAsync(created.Id);
        return CreatedAtAction(nameof(GetUserById), new { id = created.Id }, response);
    }

    /// <summary>
    /// Gets a filtered, sorted and paged list of users (Admin only).
    /// </summary>
    [HttpGet]
    [Authorize(Roles = UserRoles.Admin)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<UserResponseDto>>> GetUsers(
        [FromQuery] string? search,
        [FromQuery] int? roleId,
        [FromQuery] bool? isActive,
        [FromQuery] string? sortBy,
        [FromQuery] bool descending = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var users = await userService.GetAllUsersAsync(
            search, roleId, isActive, sortBy, descending, page, pageSize);

        return Ok(users);
    }

    /// <summary>
    /// Gets a single user by ID (Admin only).
    /// </summary>
    [HttpGet("{id:int}")]
    [Authorize(Roles = UserRoles.Admin)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponseDto>> GetUserById(int id)
    {
        var user = await userService.GetUserByIdAsync(id);
        if (user is null)
            return NotFound();

        return Ok(user);
    }

    /// <summary>
    /// Gets all drivers (Admin and SafetyManager).
    /// </summary>
    [HttpGet("drivers")]
    [Authorize(Roles = UserRoles.Admin + "," + UserRoles.SafetyManger)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<UserResponseDto>>> GetDrivers()
    {
        var drivers = await userService.GetUsersByRoleAsync(UserRoles.Driver);
        return Ok(drivers);
    }

    /// <summary>
    /// Deactivates a user account; the user can no longer log in (Admin only).
    /// </summary>
    [HttpPatch("{id:int}/deactivate")]
    [Authorize(Roles = UserRoles.Admin)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponseDto>> DeactivateUser(int id)
    {
        if (id == GetCurrentUserId())
            return BadRequest(new { message = "You cannot deactivate your own account." });

        var result = await userService.ChangeUserStatus(id, (int)UserStatus.Deactive);
        return Ok(result);
    }

    private int GetCurrentUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? User.FindFirst("sub")?.Value
                    ?? User.FindFirst("id")?.Value;

        if (int.TryParse(claim, out var id))
            return id;

        throw new UnauthorizedAccessException("User identifier is missing or invalid in token.");
    }
}