using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Repository;
using SafeDrive.Infra.Data;
using SafeDrive.Infra.Queries;

namespace SafeDrive.Infra.Repository;

public class ScoreHistoryRepository(AppDbContext db) : IScoreHistoryRepository
{
    public Task<List<DriverScoreHistory>> GetByDriverIdAsync(
        int driverId,
        DateTime fromDate,
        DateTime toDate)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(driverId);

        return DriverWeeklyScoreHistoryQuery
            .ApplyFilter(db.DriverScoreHistories.AsNoTracking(), fromDate, toDate, driverId)
            .OrderBy(h => h.Date)
            .ThenBy(h => h.Id)
            .ToListAsync();
    }

    public Task<List<DriverScoreHistory>> GetByDateRangeAsync(
        DateTime fromDate,
        DateTime toDate)
    {
        return DriverWeeklyScoreHistoryQuery
            .ApplyFilter(db.DriverScoreHistories.AsNoTracking(), fromDate, toDate)
            .OrderBy(h => h.Date)
            .ThenBy(h => h.DriverId)
            .ThenBy(h => h.Id)
            .ToListAsync();
    }

    public Task<DriverScoreHistory?> GetByDriverAndDateAsync(
        int driverId,
        DateTime date)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(driverId);

        var targetDate = DriverWeeklyScoreHistoryQuery.ToUtcDate(date);
        var nextDay = DateTime.SpecifyKind(targetDate.AddDays(1), DateTimeKind.Utc);

        return db.DriverScoreHistories
            .FirstOrDefaultAsync(h =>
                h.DriverId == driverId &&
                h.Date >= targetDate &&
                h.Date < nextDay);
    }

    public async Task AddAsync(DriverScoreHistory history)
    {
        ArgumentNullException.ThrowIfNull(history);

        history.Date = DriverWeeklyScoreHistoryQuery.ToUtcDate(history.Date);

        db.DriverScoreHistories.Add(history);
        await db.SaveChangesAsync();
    }

    public async Task UpdateAsync(DriverScoreHistory history)
    {
        ArgumentNullException.ThrowIfNull(history);

        history.Date = DriverWeeklyScoreHistoryQuery.ToUtcDate(history.Date);

        if (db.Entry(history).State == EntityState.Detached)
            db.DriverScoreHistories.Update(history);

        await db.SaveChangesAsync();
    }
}
