using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Repository;
using SafeDrive.Infra.Data;

namespace SafeDrive.Infra.Repository;

public class DriverBadgeRepository(AppDbContext db) : IDriverBadgeRepository
{
    public Task<List<DriverBadge>> GetByDriverIdAsync(int driverId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(driverId);

        return db.DriverBadges
            .AsNoTracking()
            .Include(x => x.Badge)
            .Include(x => x.Driver)
            .Where(x => x.DriverId == driverId)
            .OrderByDescending(x => x.EarnedAt)
            .ThenByDescending(x => x.Id)
            .ToListAsync();
    }

    public Task<List<DriverBadge>> GetByBadgeAndPeriodAsync(int badgeId, string awardPeriod)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(badgeId);
        ArgumentException.ThrowIfNullOrWhiteSpace(awardPeriod);

        var normalizedPeriod = awardPeriod.Trim();
        return db.DriverBadges
            .AsNoTracking()
            .Include(x => x.Badge)
            .Include(x => x.Driver)
            .Where(x => x.BadgeId == badgeId && x.AwardPeriod == normalizedPeriod)
            .OrderByDescending(x => x.EarnedAt)
            .ThenBy(x => x.Id)
            .ToListAsync();
    }

    public Task<bool> ExistsAsync(int driverId, int badgeId, string awardPeriod)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(driverId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(badgeId);
        ArgumentException.ThrowIfNullOrWhiteSpace(awardPeriod);

        var normalizedPeriod = awardPeriod.Trim();
        return db.DriverBadges
            .AsNoTracking()
            .AnyAsync(x =>
                x.DriverId == driverId &&
                x.BadgeId == badgeId &&
                x.AwardPeriod == normalizedPeriod);
    }

    public async Task<DriverBadge> AddAsync(DriverBadge driverBadge)
    {
        ArgumentNullException.ThrowIfNull(driverBadge);

        driverBadge.AwardPeriod = driverBadge.AwardPeriod.Trim();
        driverBadge.EarnedAt = driverBadge.EarnedAt.Kind switch
        {
            DateTimeKind.Utc => driverBadge.EarnedAt,
            DateTimeKind.Local => driverBadge.EarnedAt.ToUniversalTime(),
            _ => DateTime.SpecifyKind(driverBadge.EarnedAt, DateTimeKind.Utc)
        };

        db.DriverBadges.Add(driverBadge);
        try
        {
            await db.SaveChangesAsync();
            return driverBadge;
        }
        catch
        {
            db.Entry(driverBadge).State = EntityState.Detached;
            throw;
        }
    }
}
