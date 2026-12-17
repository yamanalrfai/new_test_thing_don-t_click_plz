using MailKit;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using SafeDrive.Core.Service;

namespace SafeDrive.Infra.Email;

public class SmtpEmailService : IEmailService
{
    private readonly SmtpSettings _settings;
    private readonly ILogger<SmtpEmailService> _logger;
    private readonly Func<ISmtpClient> _clientFactory;

    // clientFactory exists so tests can replace the real SMTP connection.
    public SmtpEmailService(
        IOptions<SmtpSettings> options,
        ILogger<SmtpEmailService> logger,
        Func<ISmtpClient>? clientFactory = null)
    {
        _settings = options.Value;
        _logger = logger;
        _clientFactory = clientFactory ?? (() => new SmtpClient());
    }

    public async Task SendAsync(
        string to,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(to))
            throw new ArgumentException("Recipient email is required.", nameof(to));
        if (string.IsNullOrWhiteSpace(subject))
            throw new ArgumentException("Email subject is required.", nameof(subject));
        ArgumentNullException.ThrowIfNull(htmlBody);

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_settings.FromName, _settings.FromAddress));
        message.To.Add(MailboxAddress.Parse(to.Trim()));
        message.Subject = subject;
        message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

        using var client = _clientFactory();

        await client.ConnectAsync(
            _settings.Host,
            _settings.Port,
            _settings.Security,
            cancellationToken);

        if (!string.IsNullOrWhiteSpace(_settings.Username))
            await client.AuthenticateAsync(
                _settings.Username,
                _settings.Password ?? string.Empty,
                cancellationToken);

        await client.SendAsync(message, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);

        _logger.LogInformation("Email '{Subject}' sent to {Recipient}.", subject, to);
    }
}
