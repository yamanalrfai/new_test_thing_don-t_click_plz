
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;

namespace SafeDrive.Core.Repository;

public interface IDrivingEventRepository
{
    Task<DrivingEvent?> GetByIdAsync(int eventId);
    Task<DrivingEvent?> GetWithTripAsync(int eventId);
    Task<List<DrivingEvent>> GetByTripIdAsync(int tripId);
    Task<List<DrivingEvent>> GetByDriverIdAsync(int driverId);
    Task<List<DrivingEvent>> GetByReviewStatusAsync(EventReviewStatus status);
    Task<List<DrivingEvent>> GetByDateRangeAsync(DateTime fromDate, DateTime toDate);
    Task<DrivingEvent> CreateAsync(DrivingEvent drivingEvent);
    Task<List<DrivingEvent>> GetDisputedEventsAsync();
    Task UpdateAsync(DrivingEvent drivingEvent);
}
