using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Repository;
using SafeDrive.Infra.Data;

namespace SafeDrive.Infra.Repository;

public class BadgeRepository(AppDbContext db) : IBadgeRepository
{
    public Task<List<Badge>> GetAllAsync() =>
        db.Badges
            .AsNoTracking()
            .OrderBy(b => b.Id)
            .ToListAsync();

    public Task<Badge?> GetByIdAsync(int id)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);

        return db.Badges
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == id);
    }

    public Task<Badge?> GetByNameAsync(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var normalized = name.Trim();
        return db.Badges
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Name == normalized);
    }

    public async Task<Badge> AddAsync(Badge badge)
    {
        ArgumentNullException.ThrowIfNull(badge);

        db.Badges.Add(badge);
        try
        {
            await db.SaveChangesAsync();
            return badge;
        }
        catch
        {
            db.Entry(badge).State = EntityState.Detached;
            throw;
        }
    }
}
