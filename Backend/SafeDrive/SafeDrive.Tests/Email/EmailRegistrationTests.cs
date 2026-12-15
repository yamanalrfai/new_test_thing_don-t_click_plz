using Hangfire;
using Hangfire.Common;
using Hangfire.States;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;
using SafeDrive.API.Jobs;
using SafeDrive.Core.DTOs.WeeklyScorecards;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using SafeDrive.Infra.Email;
using SafeDrive.Infra.Service;

namespace SafeDrive.Tests.Email;

// The real DI container must fill the optional constructor parameters used by FR-27.
public class EmailRegistrationTests
{
    [Fact]
    public void EmailService_ResolvesWithSettingsAndDefaultSmtpClient()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.Configure<SmtpSettings>(settings => settings.Host = "mail.test");
        services.AddScoped<IEmailService, SmtpEmailService>();
        services.AddScoped<WeeklyScorecardEmailJob>();

        using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        using var scope = provider.CreateScope();

        Assert.IsType<SmtpEmailService>(scope.ServiceProvider.GetRequiredService<IEmailService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<WeeklyScorecardEmailJob>());
        Assert.Equal("mail.test", scope.ServiceProvider.GetRequiredService<IOptions<SmtpSettings>>().Value.Host);
    }

    [Fact]
    public async Task WeeklyScorecardJob_ReceivesTheHangfireClientFromTheContainer()
    {
        var queued = new List<Job>();
        var jobs = new Mock<IBackgroundJobClient>();
        jobs.Setup(j => j.Create(It.IsAny<Job>(), It.IsAny<IState>()))
            .Callback<Job, IState>((job, _) => queued.Add(job))
            .Returns("job-id");

        var weekly = new Mock<IWeeklyScorecardService>();
        weekly
            .Setup(s => s.GetWeeklyScorecardsAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync([new WeeklyScorecardDto(
                1, "Driver 1", "driver@example.com", 90m, SafeDrive.Core.Enums.RiskLevel.Low,
                DateTime.UtcNow.AddDays(-7), DateTime.UtcNow, [])]);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(weekly.Object);
        services.AddSingleton(jobs.Object);
        services.AddScoped<WeeklyScorecardJob>();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        await scope.ServiceProvider.GetRequiredService<WeeklyScorecardJob>().ExecuteAsync();

        Assert.Equal(typeof(WeeklyScorecardEmailJob), Assert.Single(queued).Type);
    }

    [Fact]
    public async Task DashboardService_ReceivesTheUserRepositoryFromTheContainer()
    {
        var users = new Mock<IUserRepository>();
        users.Setup(r => r.GetUserByIdAsync(7)).ReturnsAsync((SafeDrive.Core.Entities.User.User?)null);

        var services = new ServiceCollection();
        services.AddSingleton(new Mock<IScoreHistoryRepository>().Object);
        services.AddSingleton(new Mock<IDrivingEventRepository>().Object);
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(users.Object);
        services.AddScoped<IDashboardService, DashboardService>();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        // NotFound (not "repository is not configured") proves the container injected IUserRepository.
        await Assert.ThrowsAsync<SafeDrive.Core.Exceptions.NotFoundException>(
            () => scope.ServiceProvider.GetRequiredService<IDashboardService>().GetDriverScorecardAsync(7));
    }
}
