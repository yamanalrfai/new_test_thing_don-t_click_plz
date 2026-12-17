using MailKit.Security;

namespace SafeDrive.Infra.Email;

// Bound from the "Smtp" section of appsettings (see appsettings.Example.json).
// Keep real values in user secrets or environment variables, never in Git.
public class SmtpSettings
{
    public const string SectionName = "Smtp";

    public string Host { get; set; } = "localhost";

    public int Port { get; set; } = 2525;

    // Auto uses STARTTLS or SSL when the server offers it and plain text otherwise,
    // which works for smtp4dev and Mailtrap alike.
    public SecureSocketOptions Security { get; set; } = SecureSocketOptions.Auto;

    // Leave empty for servers without authentication (smtp4dev).
    public string? Username { get; set; }

    public string? Password { get; set; }

    public string FromAddress { get; set; } = "noreply@safedrive.test";

    public string FromName { get; set; } = "SafeDrive";
}
