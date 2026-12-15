using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MimeKit;
using Moq;
using SafeDrive.Infra.Email;

namespace SafeDrive.Tests.Email;

// FR-27: SMTP email service (tested without a real mail server).
public class SmtpEmailServiceTests
{
    private readonly Mock<ISmtpClient> _client = new();
    private MimeMessage? _sent;

    private SmtpEmailService CreateService(SmtpSettings? settings = null)
    {
        settings ??= new SmtpSettings
        {
            Host = "mail.test",
            Port = 2525,
            FromAddress = "noreply@safedrive.test",
            FromName = "SafeDrive"
        };

        // MailKit routes a MimeMessage through one of these two interface overloads.
        _client
            .Setup(c => c.SendAsync(It.IsAny<ISendRequest>(), It.IsAny<CancellationToken>()))
            .Callback<ISendRequest, CancellationToken>((request, _) => _sent = request.Message)
            .ReturnsAsync((SendResult)null!);
        _client
            .Setup(c => c.SendAsync(It.IsAny<FormatOptions>(), It.IsAny<ISendRequest>(), It.IsAny<CancellationToken>()))
            .Callback<FormatOptions, ISendRequest, CancellationToken>((_, request, _) => _sent = request.Message)
            .ReturnsAsync((SendResult)null!);

        return new SmtpEmailService(
            Options.Create(settings),
            NullLogger<SmtpEmailService>.Instance,
            () => _client.Object);
    }

    [Fact]
    public async Task SendAsync_ConnectsWithSettingsSendsTheMessageAndDisconnects()
    {
        var service = CreateService();

        await service.SendAsync("sara@example.com", "Hello", "<p>Hi</p>");

        _client.Verify(c => c.ConnectAsync(
            "mail.test", 2525, SecureSocketOptions.Auto, It.IsAny<CancellationToken>()), Times.Once);
        _client.Verify(c => c.DisconnectAsync(true, It.IsAny<CancellationToken>()), Times.Once);

        Assert.NotNull(_sent);
        Assert.Equal("Hello", _sent!.Subject);
        Assert.Equal("sara@example.com", _sent.To.Mailboxes.Single().Address);
        Assert.Equal("noreply@safedrive.test", _sent.From.Mailboxes.Single().Address);
        Assert.Equal("SafeDrive", _sent.From.Mailboxes.Single().Name);
        Assert.Equal("<p>Hi</p>", _sent.HtmlBody);
    }

    [Fact]
    public async Task SendAsync_WithoutUsername_DoesNotAuthenticate()
    {
        var service = CreateService();

        await service.SendAsync("sara@example.com", "Hello", "<p>Hi</p>");

        _client.Verify(c => c.AuthenticateAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SendAsync_WithUsername_Authenticates()
    {
        var service = CreateService(new SmtpSettings
        {
            Host = "mail.test",
            Username = "user",
            Password = "secret"
        });

        await service.SendAsync("sara@example.com", "Hello", "<p>Hi</p>");

        _client.Verify(c => c.AuthenticateAsync(
            "user", "secret", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SendAsync_BlankRecipient_ThrowsAndNeverConnects(string to)
    {
        var service = CreateService();

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.SendAsync(to, "Hello", "<p>Hi</p>"));

        _client.Verify(c => c.ConnectAsync(
            It.IsAny<string>(), It.IsAny<int>(), It.IsAny<SecureSocketOptions>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task SendAsync_BlankSubject_Throws()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.SendAsync("sara@example.com", " ", "<p>Hi</p>"));
    }

    [Fact]
    public async Task SendAsync_InvalidRecipientAddress_ThrowsAndNeverConnects()
    {
        var service = CreateService();

        await Assert.ThrowsAnyAsync<FormatException>(
            () => service.SendAsync("not-an-email", "Hello", "<p>Hi</p>"));

        _client.Verify(c => c.ConnectAsync(
            It.IsAny<string>(), It.IsAny<int>(), It.IsAny<SecureSocketOptions>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task SendAsync_WhenTheServerIsUnreachable_PropagatesTheFailure()
    {
        var service = CreateService();
        _client
            .Setup(c => c.ConnectAsync(
                It.IsAny<string>(), It.IsAny<int>(), It.IsAny<SecureSocketOptions>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("SMTP server is down."));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.SendAsync("sara@example.com", "Hello", "<p>Hi</p>"));

        Assert.Null(_sent);
    }
}
