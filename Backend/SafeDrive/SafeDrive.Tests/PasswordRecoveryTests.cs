using System.Security.Cryptography;
using System.Text;
using FluentValidation;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Moq;
using SafeDrive.API.Middleware;
using SafeDrive.Core.DTOs.Auth;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using SafeDrive.Core.Validators;
using SafeDrive.Infra.Data;
using SafeDrive.Infra.Email;
using SafeDrive.Infra.Repository;
using SafeDrive.Infra.Security;
using SafeDrive.Infra.Service;

namespace SafeDrive.Tests;

public sealed class PasswordRecoveryTests : IDisposable
{
    private const string Email = "driver+1@example.com";
    private const string Original = "First!123";
    private const string Next = "Second!123";
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    private readonly AppDbContext db;
    private readonly PasswordRecoveryService recovery;
    private readonly BcryptPasswordHasher hasher = new();
    private readonly List<string> links = [];
    private readonly Mock<TimeProvider> clock = new();
    private readonly DateTimeOffset start = DateTimeOffset.UtcNow;
    private readonly JWTsetting jwt = new()
    {
        Key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)),
        Issuer = "test", Audience = "test", ExpiresInHours = 1
    };

    public PasswordRecoveryTests()
    {
        connection.Open();
        db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        db.Database.EnsureCreated();
        db.Users.Add(new User { Email = Email, FullName = "Driver", Role = new Role { Name = "Driver" },
            PasswordHash = hasher.Hash(Original), PhoneNumber = "1234567890" });
        db.SaveChanges();
        db.ChangeTracker.Clear();
        clock.Setup(c => c.GetUtcNow()).Returns(start);
        var sender = new Mock<IPasswordResetEmailSender>();
        sender.Setup(s => s.SendResetLinkAsync(Email, "Driver", It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, string, string, CancellationToken>((_, _, url, _) => { links.Add(url); delivery?.TrySetResult(url); })
            .Returns(Task.CompletedTask);
        recovery = new PasswordRecoveryService(new UserRepository(db), new PasswordResetTokenRepository(db),
            sender.Object, hasher, new ForgotPasswordDtoValidator(), new ResetPasswordDtoValidator(),
            Options.Create(new PasswordRecoveryOptions { ResetPasswordUrl = "https://example.com/reset" }), clock.Object);
    }

    private async Task<ResetPasswordDto> RequestAsync()
    {
        await recovery.RequestResetAsync(new(Email.ToUpperInvariant()));
        var link = links.Last();
        Assert.StartsWith("https://example.com/reset#email=driver%2B1%40example.com&token=", link);
        return new(Email, link.Split("&token=")[1], Next, Next);
    }

    private async Task<bool> AcceptsAsync(string token)
    {
        db.ChangeTracker.Clear();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IUserRepository>(new UserRepository(db));
        services.AddAuthentication("Bearer").AddJwtBearer(o =>
        {
            o.TokenValidationParameters = new TokenValidationParameters
            {
                ValidIssuer = jwt.Issuer, ValidAudience = jwt.Audience,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key))
            };
            o.Events = new JwtBearerEvents { OnTokenValidated = JwtVersionValidation.ValidateAsync };
        });
        await using var provider = services.BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = provider };
        context.Request.Headers.Authorization = "Bearer " + token;
        return (await context.AuthenticateAsync("Bearer")).Succeeded;
    }

    [Fact]
    public async Task Reset_RevokesOldJwt_ChangesLogin_AndConsumesAllLinks()
    {
        var auth = new AuthService(new UserRepository(db), hasher,
            new JwtTokenService(Options.Create(jwt)), new ChangePasswordDtoValidator());
        var before = await auth.loginAsync(new(Email, Original));
        Assert.True(await AcceptsAsync(before.Token));
        var first = await RequestAsync();
        var row = await db.Set<PasswordResetToken>().AsNoTracking().SingleAsync();
        Assert.Equal(Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(first.Token))), row.TokenHash);
        Assert.Equal(start.UtcDateTime.AddMinutes(15), row.ExpiresAtUtc);
        clock.Setup(c => c.GetUtcNow()).Returns(start.AddMinutes(2));
        var second = await RequestAsync();
        await recovery.ResetPasswordAsync(second);
        Assert.False(await AcceptsAsync(before.Token));
        var user = await db.Users.AsNoTracking().SingleAsync();
        Assert.Equal(1, user.TokenVersion);
        Assert.False(user.MustChangePassword);
        Assert.True(hasher.Verify(Next, user.PasswordHash));
        Assert.All(await db.Set<PasswordResetToken>().AsNoTracking().ToListAsync(), t => Assert.NotNull(t.UsedAtUtc));
        await Assert.ThrowsAsync<ValidationException>(() => recovery.ResetPasswordAsync(first with
            { NewPassword = Original, ConfirmPassword = Original }));
        await Assert.ThrowsAsync<ValidationException>(() => recovery.ResetPasswordAsync(second with
            { NewPassword = Original, ConfirmPassword = Original }));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => auth.loginAsync(new(Email, Original)));
        Assert.True(await AcceptsAsync((await auth.loginAsync(new(Email, Next))).Token));
    }

    [Fact]
    public async Task InvalidOrExpiredLink_LeavesPasswordUnchanged()
    {
        var dto = await RequestAsync();
        await Assert.ThrowsAsync<ValidationException>(() => recovery.ResetPasswordAsync(dto with { Email = "other@example.com" }));
        await Assert.ThrowsAsync<ValidationException>(() => recovery.ResetPasswordAsync(dto with { Token = new string('0', 64) }));
        await Assert.ThrowsAsync<ValidationException>(() => recovery.ResetPasswordAsync(dto with
            { NewPassword = Original, ConfirmPassword = Original }));
        clock.Setup(c => c.GetUtcNow()).Returns(start.AddMinutes(15));
        await Assert.ThrowsAsync<ValidationException>(() => recovery.ResetPasswordAsync(dto));
        var user = await db.Users.AsNoTracking().SingleAsync();
        Assert.True(hasher.Verify(Original, user.PasswordHash));
        Assert.Equal(0, user.TokenVersion);
    }

    [Fact]
    public async Task UnknownDisabledAndRepeatedRequests_DoNotSendAdditionalMail()
    {
        var dto = await RequestAsync();
        await recovery.RequestResetAsync(new(Email));
        await recovery.RequestResetAsync(new("unknown@example.com"));
        clock.Setup(c => c.GetUtcNow()).Returns(start.AddMinutes(2));
        (await db.Users.SingleAsync()).IsActive = false;
        await db.SaveChangesAsync();
        await recovery.RequestResetAsync(new(Email));
        Assert.Single(links);
        Assert.Single(await db.Set<PasswordResetToken>().ToListAsync());
        await Assert.ThrowsAsync<ValidationException>(() => recovery.ResetPasswordAsync(dto));
    }

    [Fact]
    public async Task ChangePassword_InvalidatesLink_AndKeepsCurrentSession()
    {
        var dto = await RequestAsync();
        var auth = new AuthService(new UserRepository(db), hasher,
            new JwtTokenService(Options.Create(jwt)), new ChangePasswordDtoValidator());
        var before = await auth.loginAsync(new(Email, Original));
        var user = await db.Users.SingleAsync();
        await auth.ChangePasswordAsync(user.Id, new(Original, Next, Next));
        Assert.True(await AcceptsAsync(before.Token));
        Assert.NotNull((await db.Set<PasswordResetToken>().AsNoTracking().SingleAsync()).UsedAtUtc);
        await Assert.ThrowsAsync<ValidationException>(() => recovery.ResetPasswordAsync(dto with
            { NewPassword = Original, ConfirmPassword = Original }));
    }

    [Fact]
    public async Task FailedConsumption_RollsBackThePasswordAndVersion()
    {
        var dto = await RequestAsync();
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER IgnoreConsumption BEFORE UPDATE ON PasswordResetTokens
            BEGIN SELECT RAISE(IGNORE); END;
            """);
        await Assert.ThrowsAsync<ValidationException>(() => recovery.ResetPasswordAsync(dto));
        var user = await db.Users.AsNoTracking().SingleAsync();
        Assert.Equal(0, user.TokenVersion);
        Assert.True(hasher.Verify(Original, user.PasswordHash));
    }

    [Fact]
    public async Task Controller_QueuesRequest_AndCompletesReset()
    {
        await using var services = new ServiceCollection()
            .AddSingleton<IPasswordRecoveryService>(recovery).BuildServiceProvider();
        using var queue = new SafeDrive.API.Jobs.PasswordRecoveryQueue(
            services.GetRequiredService<IServiceScopeFactory>(),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<SafeDrive.API.Jobs.PasswordRecoveryQueue>.Instance,
            Options.Create(new PasswordRecoveryOptions { ResetPasswordUrl = "https://example.com/reset" }));
        var controller = new SafeDrive.API.Controllers.PasswordRecoveryController(
            recovery, queue, new ForgotPasswordDtoValidator());
        var sent = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        delivery = sent;
        await queue.StartAsync(default);
        try
        {
            var accepted = await controller.ForgotPassword(new(Email), default);
            Assert.IsType<Microsoft.AspNetCore.Mvc.AcceptedResult>(accepted);
            var link = await sent.Task.WaitAsync(TimeSpan.FromSeconds(10));
            var result = await controller.ResetPassword(new(Email, link.Split("&token=")[1], Next, Next), default);
            Assert.IsType<Microsoft.AspNetCore.Mvc.NoContentResult>(result);
        }
        finally { await queue.StopAsync(default); }
    }

    private TaskCompletionSource<string>? delivery;
    public void Dispose()
    {
        db.Dispose();
        connection.Dispose();
    }
}

public class PasswordRecoveryUnitTests
{
    [Fact]
    public void ResetValidator_RejectsMalformedTokenAndMismatchedPasswords()
    {
        var result = new ResetPasswordDtoValidator().Validate(new ResetPasswordDto(
            "a@example.com", new string('G', 64), "newPassword", "different"));
        Assert.Contains(result.Errors, e => e.PropertyName == "Token");
        Assert.Contains(result.Errors, e => e.PropertyName == "ConfirmPassword");
    }

    [Fact]
    public async Task Email_EncodesNameAndUrl()
    {
        var mail = new Mock<IEmailService>();
        await new MailKitPasswordResetEmailSender(mail.Object).SendResetLinkAsync(
            "a@example.com", "<Driver>", "https://example.com/#email=a&token=b");
        mail.Verify(m => m.SendAsync("a@example.com", It.IsAny<string>(), It.Is<string>(
            html => html.Contains("&lt;Driver&gt;") && html.Contains("&amp;token=b")), default), Times.Once);
    }
}

