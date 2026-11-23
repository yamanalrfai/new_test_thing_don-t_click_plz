using SafeDrive.Core.Entities;
using SafeDrive.Core.Repository;
using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Infra.Repository
{
    public class ScoreHistoryRepository : IScoreHistoryRepository
    {
        public Task AddAsync(DriverScoreHistory history)
        {
            throw new NotImplementedException();
        }

        public Task<DriverScoreHistory?> GetByDriverAndDateAsync(int driverId, DateTime date)
        {
            throw new NotImplementedException();
        }

        public Task<List<DriverScoreHistory>> GetByDriverIdAsync(int driverId, DateTime fromDate, DateTime toDate)
        {
            throw new NotImplementedException();
        }

        public Task UpdateAsync(DriverScoreHistory history)
        {
            throw new NotImplementedException();
        }
    }
}
