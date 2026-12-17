using SafeDrive.Core.Entities.User;

namespace SafeDrive.Core.Repository;

public interface IPasswordResetTokenRepository
{
    Task<bool> HasRecentRequestAsync(int userId, DateTime afterUtc, CancellationToken cancellationToken = default);
    Task CreateAsync(PasswordResetToken token, CancellationToken cancellationToken = default);
    Task<User?> FindResetUserAsync(string normalizedEmail, string hashedToken, DateTime nowUtc,
        CancellationToken cancellationToken = default);
    Task<bool> ResetPasswordAsync(string normalizedEmail, string hashedToken, string newPasswordHash,
        DateTime nowUtc, CancellationToken cancellationToken = default);
}
