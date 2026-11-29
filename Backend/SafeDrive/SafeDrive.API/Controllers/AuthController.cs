using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeDrive.Core.DTOs.Auth;
using SafeDrive.Core.DTOs.User;
using SafeDrive.Core.Service;
using static SafeDrive.Core.DTOs.Auth.LoginDto;

namespace SafeDrive.API.Controllers;

[ApiController]
[Route("api/auth")]
[Authorize]
public class AuthController(IAuthService authService, IUserService userService) : ControllerBase
{
    /// <summary>
    /// Logs in with email and password and returns a JWT.
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponseDto>> Login([FromBody] LogonRequestDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.email) || string.IsNullOrWhiteSpace(dto.password))
            return BadRequest(new { message = "Email and password are required." });

        try
        {
            var result = await authService.loginAsync(dto);
            return Ok(result);
        }
        catch (UnauthorizedAccessException ex)
        {
            // Remove this try/catch once GlobalExceptionHandler is registered in Program.cs.
            return Unauthorized(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Changes the password of the authenticated user (required on first login).
    /// </summary>
    [HttpPost("changepassword")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        // TODO(#20): validate with ChangePasswordDtoValidator once it is merged.
        await authService.ChangePasswordAsync(GetCurrentUserId(), dto);
        return NoContent();
    }

    /// <summary>
    /// Gets the profile of the authenticated user.
    /// </summary>
    [HttpGet("me")]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponseDto>> GetMe()
    {
        var user = await userService.GetUserByIdAsync(GetCurrentUserId());
        if (user is null)
            return NotFound();

        return Ok(user);
    }

    // TODO(#20): PUT api/auth/profile
    // Blocked: IUserService.EditProfileAsync has no userId parameter,
    // and EditUserRequestDto contains a Stream (cannot be bound from JSON).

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