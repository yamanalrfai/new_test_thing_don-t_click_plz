using Hangfire;
using Microsoft.Extensions.Logging;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Enums.User;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;

namespace SafeDrive.Infra.Jobs;

public sealed class HighRiskFlaggingJob(
    IUserRepository userRepository,
    INotificationRepository notificationRepository,
    INotificationService notificationService,
    TimeProvider timeProvider,
    ILogger<HighRiskFlaggingJob> logger)
{
    private const string AlertTitle = "Driver became High risk";

    [AutomaticRetry(Attempts = 2)]
    [DisableConcurrentExecution(timeoutInSeconds: 120)]
    public async Task ExecuteAsync()
    {
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var cutoffUtc = nowUtc.AddHours(-24);

        var drivers = await userRepository
            .GetUsersByRoleAsync(UserRoles.Driver);

        var highRiskDrivers = drivers
            .Where(d =>
                d.IsActive &&
                d.Status == UserStatus.Active &&
                d.RiskLevel == RiskLevel.High)
            .ToList();

        if (highRiskDrivers.Count == 0)
        {
            logger.LogInformation(
                "No active high-risk drivers found.");

            return;
        }

        var managers = await userRepository
            .GetUsersByRoleAsync(UserRoles.SafetyManger);

        var activeManagers = managers
            .Where(m =>
                m.IsActive &&
                m.Status == UserStatus.Active)
            .ToList();

        var notificationsSent = 0;

        foreach (var manager in activeManagers)
        {
            var existingNotifications =
                await notificationRepository
                    .GetByUserIdAsync(manager.Id);

            foreach (var driver in highRiskDrivers)
            {
                var link = $"/drivers/{driver.Id}";

                var alreadyNotified =
                    existingNotifications.Any(n =>
                        n.Title == AlertTitle &&
                        n.Link == link &&
                        n.CreatedAt >= cutoffUtc);

                if (alreadyNotified)
                    continue;

                var message =
                    $"{driver.FullName} is currently High risk " +
                    $"(score: {driver.CurrentScore:0.##}).";

                await notificationService.CreateAsync(
                    manager.Id,
                    AlertTitle,
                    message,
                    link);

                notificationsSent++;
            }
        }

        logger.LogInformation(
            "High-risk flagging completed. " +
            "High-risk drivers: {DriverCount}, " +
            "Notifications created: {NotificationCount}.",
            highRiskDrivers.Count,
            notificationsSent);
    }
}