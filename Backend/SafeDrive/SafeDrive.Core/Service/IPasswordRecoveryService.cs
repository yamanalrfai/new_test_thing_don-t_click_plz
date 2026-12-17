using SafeDrive.Core.DTOs.Auth;

namespace SafeDrive.Core.Service;

public interface IPasswordRecoveryService
{
    Task RequestResetAsync(ForgotPasswordDto dto, CancellationToken cancellationToken = default);
    Task ResetPasswordAsync(ResetPasswordDto dto, CancellationToken cancellationToken = default);
}
