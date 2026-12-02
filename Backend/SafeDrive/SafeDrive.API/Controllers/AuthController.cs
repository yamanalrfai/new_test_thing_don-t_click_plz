using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SafeDrive.Core.DTOs.Auth;
using SafeDrive.Core.DTOs.User;
using SafeDrive.Core.Service;
using SafeDrive.Core.Storage;
using static SafeDrive.Core.DTOs.Auth.LoginDto;

namespace SafeDrive.API.Controllers;

[ApiController]
[Route("api/auth")]
[Authorize]
public class AuthController(
    IAuthService authService,
    IUserService userService,
    IImageService images) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponseDto>> Login([FromBody] LogonRequestDto dto) =>
        Ok(await authService.loginAsync(dto));

    [HttpPost("changepassword")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        await authService.ChangePasswordAsync(GetCurrentUserId(), dto);
        return NoContent();
    }

    [HttpGet("me")]
    public async Task<ActionResult<UserResponseDto>> GetMe()
    {
        var user = await userService.GetUserByIdAsync(GetCurrentUserId());
        return user is null ? NotFound() : Ok(user);
    }

    // User updates their own name/email/phone/photo URL via JSON after uploading separately.
    [HttpPut("profile")]
    public async Task<IActionResult> EditProfile([FromBody] EditUserRequestDto dto)
    {
        var updated = await userService.EditProfileAsync(GetCurrentUserId(), dto);
        if (!updated) throw new InvalidOperationException("Profile update failed.");
        return NoContent();
    }

    // Any authenticated user can upload their own future profile image.
    [HttpPost("profile/upload-image")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadProfileImage(IFormFile file)
    {
        // Require a valid authenticated user before accepting an upload.
        _ = GetCurrentUserId();
        if (file is null || file.Length == 0)
            return BadRequest(new { message = "Please select an image." });
        await using var stream = file.OpenReadStream();
        var imageUrl = await images.SaveUserImageAsync(stream, file.FileName, file.Length);
        return Ok(new { imageUrl });
    }

    private int GetCurrentUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value ?? User.FindFirst("id")?.Value;
        if (int.TryParse(claim, out var id)) return id;
        throw new UnauthorizedAccessException("User identifier is missing or invalid in token.");
    }
}
