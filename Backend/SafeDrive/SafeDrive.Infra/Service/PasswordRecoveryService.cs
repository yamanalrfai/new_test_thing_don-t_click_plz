using System.Security.Cryptography;
using System.Text;
using FluentValidation;
using Microsoft.Extensions.Options;
using SafeDrive.Core.DTOs.Auth;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums.User;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Security;
using SafeDrive.Core.Service;

namespace SafeDrive.Infra.Service;

public sealed class PasswordRecoveryOptions
{
    public string ResetPasswordUrl { get; set; } = string.Empty;
}

public sealed class PasswordRecoveryService(
    IUserRepository users, IPasswordResetTokenRepository tokens, IPasswordResetEmailSender sender,
    IPasswordHasher passwords, IValidator<ForgotPasswordDto> forgotValidator,
    IValidator<ResetPasswordDto> resetValidator, IOptions<PasswordRecoveryOptions> options,
    TimeProvider clock) : IPasswordRecoveryService
{
    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(token.ToUpperInvariant())));

    public async Task RequestResetAsync(ForgotPasswordDto dto, CancellationToken cancellationToken = default)
    {
        await forgotValidator.ValidateAndThrowAsync(dto, cancellationToken);
        var user = await users.GetUserByEmailAsync(dto.Email.Trim().ToLowerInvariant());
        if (user is not { IsActive: true, Status: UserStatus.Active }) return;

        var now = clock.GetUtcNow().UtcDateTime;
        if (await tokens.HasRecentRequestAsync(user.Id, now.AddMinutes(-1), cancellationToken)) return;

        var url = options.Value.ResetPasswordUrl;
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        await tokens.CreateAsync(new PasswordResetToken
        {
            UserId = user.Id, TokenHash = HashToken(token),
            CreatedAtUtc = now, ExpiresAtUtc = now.AddMinutes(15)
        }, cancellationToken);

        // Keep credentials in the browser fragment, out of server request logs.
        var link = $"{url}#email={Uri.EscapeDataString(user.Email)}&token={token}";
        await sender.SendResetLinkAsync(user.Email, user.FullName, link, cancellationToken);
    }

    public async Task ResetPasswordAsync(ResetPasswordDto dto, CancellationToken cancellationToken = default)
    {
        await resetValidator.ValidateAndThrowAsync(dto, cancellationToken);
        var email = dto.Email.Trim().ToLowerInvariant();
        var hash = HashToken(dto.Token);
        const string invalid = "The password reset link is invalid or has expired.";
        var user = await tokens.FindResetUserAsync(email, hash, clock.GetUtcNow().UtcDateTime, cancellationToken)
            ?? throw new ValidationException(invalid);
        if (passwords.Verify(dto.NewPassword, user.PasswordHash))
            throw new ValidationException("New password must differ from the current password.");

        var newHash = passwords.Hash(dto.NewPassword);
        if (!await tokens.ResetPasswordAsync(email, hash, newHash, clock.GetUtcNow().UtcDateTime, cancellationToken))
            throw new ValidationException(invalid);
    }
}
