using SafeDrive.Core.Entities;

namespace SafeDrive.Core.Repository
{
    public interface IScoreHistoryRepository
    {
        Task<List<DriverScoreHistory>> GetByDriverIdAsync(
            int driverId,
            DateTime fromDate,
            DateTime toDate);

        Task<List<DriverScoreHistory>> GetByDateRangeAsync(
            DateTime fromDate,
            DateTime toDate);

        Task<DriverScoreHistory?> GetByDriverAndDateAsync(
            int driverId,
            DateTime date);

        Task AddAsync(DriverScoreHistory history);

        Task UpdateAsync(DriverScoreHistory history);
    }
}
