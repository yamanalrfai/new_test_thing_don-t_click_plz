using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SafeDrive.API.Jobs;
using SafeDrive.Core.DTOs.Auth;
using SafeDrive.Core.Service;

namespace SafeDrive.API.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
[EnableRateLimiting("password-recovery")]
public sealed class PasswordRecoveryController(IPasswordRecoveryService recovery, PasswordRecoveryQueue queue,
    IValidator<ForgotPasswordDto> validator) : ControllerBase
{
    [HttpPost("forgotpassword")]
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordDto dto, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(dto, cancellationToken);
        if (!queue.TryEnqueue(dto)) return StatusCode(StatusCodes.Status503ServiceUnavailable);
        return Accepted(new { message = "If an eligible account exists, a password reset link will be sent." });
    }

    [HttpPost("resetpassword")]
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordDto dto, CancellationToken cancellationToken)
    {
        await recovery.ResetPasswordAsync(dto, cancellationToken);
        return NoContent();
    }
}
