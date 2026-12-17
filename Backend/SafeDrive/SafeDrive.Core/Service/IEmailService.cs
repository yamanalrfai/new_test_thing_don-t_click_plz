namespace SafeDrive.Core.Service;

public interface IEmailService
{
    // htmlBody must already be safe HTML: encode any user-supplied text before passing it in.
    Task SendAsync(
        string to,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken = default);
}
