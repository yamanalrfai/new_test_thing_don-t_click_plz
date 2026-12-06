using SafeDrive.Core.DTOs.DrivingEvents;
using SafeDrive.Core.Enums;
using SafeDrive.Infra.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;
using SafeDrive.Core.Mappings;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Entities;

namespace SafeDrive.Infra.Repository
{
    public class DrivingEventRepository(AppDbContext db) : IDrivingEventRepository
    {
        public Task<DrivingEvent> CreateAsync(DrivingEvent drivingEvent)
        {
            throw new NotImplementedException();
        }

        public Task<List<DrivingEvent>> GetByDateRangeAsync(DateTime fromDate, DateTime toDate)
        {
            throw new NotImplementedException();
        }

        public Task<List<DrivingEvent>> GetByDriverIdAsync(int driverId)
        {
            throw new NotImplementedException();
        }

        public Task<DrivingEvent?> GetByIdAsync(int id)
        {
            throw new NotImplementedException();
        }

        public Task<List<DrivingEvent>> GetByReviewStatusAsync(EventReviewStatus status)
        {
            throw new NotImplementedException();
        }

        public async Task<List<DrivingEvent>> GetByTripIdAsync(int tripId)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tripId);

            return await db.DrivingEvents.AsNoTracking().Include(drivingEvent => drivingEvent.Trip).ThenInclude(trip => trip.Driver)
                .Where(drivingEvent => drivingEvent.TripId == tripId)
                .ToListAsync();
        }

        

        public Task<DrivingEvent?> GetWithTripAsync(int id)
        {
            throw new NotImplementedException();
        }

        
        public Task UpdateAsync(DrivingEvent drivingEvent)
        {
            throw new NotImplementedException();
        }
    }
}
