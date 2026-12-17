using System.Threading.Channels;
using SafeDrive.Core.DTOs.Auth;
using SafeDrive.Core.Service;
using Microsoft.Extensions.Options;
using SafeDrive.Infra.Service;

namespace SafeDrive.API.Jobs;

// Queue only the request. Raw reset tokens never enter persistent job storage.
public sealed class PasswordRecoveryQueue(IServiceScopeFactory scopes, ILogger<PasswordRecoveryQueue> logger,
    IOptions<PasswordRecoveryOptions> settings)
    : BackgroundService
{
    private readonly Channel<ForgotPasswordDto> requests = Channel.CreateBounded<ForgotPasswordDto>(100);

    public bool TryEnqueue(ForgotPasswordDto request)
    {
        try
        {
            _ = settings.Value;
            return requests.Writer.TryWrite(request);
        }
        catch (OptionsValidationException ex)
        {
            logger.LogError("Invalid recovery configuration: {Failures}", string.Join(" ", ex.Failures));
            return false;
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var request in requests.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var recovery = scope.ServiceProvider.GetRequiredService<IPasswordRecoveryService>();
                await recovery.RequestResetAsync(request, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception ex)
            {
                logger.LogError("Password recovery request failed ({ErrorType}).", ex.GetType().Name);
            }
        }
    }
}
