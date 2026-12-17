using System.Net;
using SafeDrive.Core.Service;

namespace SafeDrive.Infra.Email;

public sealed class MailKitPasswordResetEmailSender(IEmailService mail) : IPasswordResetEmailSender
{
    public Task SendResetLinkAsync(string email, string name, string resetUrl, CancellationToken cancellationToken = default)
        => mail.SendAsync(email, "Reset your SafeDrive password", $"""
            <p>Hello {WebUtility.HtmlEncode(name)},</p>
            <p><a href="{WebUtility.HtmlEncode(resetUrl)}">Reset your SafeDrive password</a></p>
            <p>This link expires in 15 minutes and can only be used once.</p>
            <p>If you didn't request this, you can ignore this email.</p>
            """, cancellationToken);
}
