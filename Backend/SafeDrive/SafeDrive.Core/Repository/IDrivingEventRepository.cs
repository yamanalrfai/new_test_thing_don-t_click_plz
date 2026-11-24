using SafeDrive.Core.DTOs.DrivingEvents;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;

namespace SafeDrive.Core.Repository;
public interface IDrivingEventRepository
{ Task<DrivingEvent?> GetByIdAsync(int id);
    Task<DrivingEvent?> GetWithTripAsync(int id);
    Task<List<DrivingEvent>> GetByTripIdAsync(int tripId);
    Task<List<DrivingEvent>> GetByDriverIdAsync(int driverId);
    Task<List<DrivingEvent>> GetByReviewStatusAsync(EventReviewStatus status);
    Task<List<DrivingEvent>> GetByDateRangeAsync(DateTime fromDate, DateTime toDate);
    Task<DrivingEvent> CreateAsync(DrivingEvent drivingEvent);
    Task UpdateAsync(DrivingEvent drivingEvent);
        }
