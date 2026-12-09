using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Repository;
using SafeDrive.Infra.Data;

namespace SafeDrive.Infra.Repository;

public class ScoreHistoryRepository(AppDbContext db) : IScoreHistoryRepository
{
    public Task<List<DriverScoreHistory>> GetByDateRangeAsync(
        DateTime fromDate,
        DateTime toDate)
    {
        var from = ToUtcDate(fromDate);
        var toExclusive = DateTime.SpecifyKind(
            ToUtcDate(toDate).AddDays(1),
            DateTimeKind.Utc);

        return db.DriverScoreHistories
            .AsNoTracking()
            .Where(h => h.Date >= from && h.Date < toExclusive)
            .OrderBy(h => h.Date)
            .ThenBy(h => h.DriverId)
            .ThenBy(h => h.Id)
            .ToListAsync();
    }

    public Task<List<DriverScoreHistory>> GetByDriverIdAsync(
        int driverId,
        DateTime fromDate,
        DateTime toDate)
    {
        throw new NotImplementedException();
    }

    public Task<DriverScoreHistory?> GetByDriverAndDateAsync(
        int driverId,
        DateTime date)
    {
        throw new NotImplementedException();
    }

    public Task AddAsync(DriverScoreHistory history)
    {
        throw new NotImplementedException();
    }

    public Task UpdateAsync(DriverScoreHistory history)
    {
        throw new NotImplementedException();
    }

    private static DateTime ToUtcDate(DateTime value)
    {
        var utc = value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };

        return DateTime.SpecifyKind(utc.Date, DateTimeKind.Utc);
    }
}
