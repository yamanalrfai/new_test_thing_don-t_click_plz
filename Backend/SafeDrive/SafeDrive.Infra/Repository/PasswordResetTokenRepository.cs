using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums.User;
using SafeDrive.Core.Repository;
using SafeDrive.Infra.Data;

namespace SafeDrive.Infra.Repository;

public sealed class PasswordResetTokenRepository(AppDbContext db) : IPasswordResetTokenRepository
{
    public Task<bool> HasRecentRequestAsync(int userId, DateTime afterUtc, CancellationToken cancellationToken = default)
        => db.Set<PasswordResetToken>().AnyAsync(t => t.UserId == userId && t.CreatedAtUtc >= afterUtc, cancellationToken);

    public async Task CreateAsync(PasswordResetToken token, CancellationToken cancellationToken = default)
    {
        db.Set<PasswordResetToken>().Add(token);
        await db.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<PasswordResetToken> ValidTokens(string email, string hash, DateTime now)
        => db.Set<PasswordResetToken>().Where(t => t.TokenHash == hash && t.UsedAtUtc == null
            && t.ExpiresAtUtc > now && t.User.Email.ToLower() == email
            && t.User.IsActive && t.User.Status == UserStatus.Active);

    public Task<User?> FindResetUserAsync(string normalizedEmail, string hashedToken, DateTime nowUtc,
        CancellationToken cancellationToken = default)
        => ValidTokens(normalizedEmail, hashedToken, nowUtc).AsNoTracking()
            .Select(t => t.User).SingleOrDefaultAsync(cancellationToken);

    public async Task<bool> ResetPasswordAsync(string normalizedEmail, string hashedToken, string newPasswordHash,
        DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var candidate = await FindResetUserAsync(normalizedEmail, hashedToken, nowUtc, cancellationToken);
        if (candidate is null) return false;

        // Serialize resets for this account, including requests using different links.
        var updated = await db.Users.Where(u => u.Id == candidate.Id && u.TokenVersion == candidate.TokenVersion
                && u.PasswordHash == candidate.PasswordHash && u.Email.ToLower() == normalizedEmail
                && u.IsActive && u.Status == UserStatus.Active)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.PasswordHash, newPasswordHash)
                .SetProperty(u => u.MustChangePassword, false)
                .SetProperty(u => u.TokenVersion, u => u.TokenVersion + 1), cancellationToken);
        if (updated != 1) return false;

        var tokens = db.Set<PasswordResetToken>().Where(t => t.UserId == candidate.Id && t.UsedAtUtc == null);
        var consumed = await tokens.Where(t => t.TokenHash == hashedToken && t.ExpiresAtUtc > nowUtc)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.UsedAtUtc, nowUtc), cancellationToken);
        if (consumed != 1) return false; // Disposal rolls back the password update.

        await tokens.ExecuteUpdateAsync(s => s.SetProperty(t => t.UsedAtUtc, nowUtc), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}
