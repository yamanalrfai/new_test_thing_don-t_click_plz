namespace SafeDrive.Core.Service;

public interface IPasswordResetEmailSender
{
    Task SendResetLinkAsync(string email, string name, string resetUrl, CancellationToken cancellationToken = default);
}
