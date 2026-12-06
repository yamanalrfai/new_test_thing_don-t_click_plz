using SafeDrive.Core.DTOs.DrivingEvents;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Mappings;
using SafeDrive.Core.Repository;
using System.Collections.Generic;

namespace SafeDrive.Infra.Service
{
    public class DrivingEventService(IDrivingEventRepository repo) : IDrivingEventService
    {
        public Task<DrivingEventResponseDto> AcceptAsync(int eventId, int managerId)
        {
            throw new NotImplementedException();
        }

        public Task<DrivingEventResponseDto> CreateAsync(int driverId, CreateDrivingEventDto dto)
        {
            throw new NotImplementedException();
        }

        public Task<DrivingEventResponseDto> CreateAsync(int tripId, int driverId, CreateDrivingEventDto dto)
        {
            throw new NotImplementedException();
        }

        public Task<DrivingEventResponseDto> DismissAsync(int eventId, int managerId, DismissEventDto dto)
        {
            throw new NotImplementedException();
        }

        public Task<DrivingEventResponseDto> DisputeAsync(int eventId, int driverId, DisputeEventDto dto)
        {
            throw new NotImplementedException();
        }

        public Task<DrivingEventResponseDto> GetByIdAsync(int eventId, int currentUserId, bool canViewAll)
        {
            throw new NotImplementedException();
        }

        public async Task<List<DrivingEventResponseDto>> GetByTripIdAsync(int tripId, int currentUserId, bool canViewAll)
        {

            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tripId);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(currentUserId);

            var drivingEvents = await repo.GetByTripIdAsync(tripId);
            if (!canViewAll && drivingEvents.FirstOrDefault()?.Trip.DriverId != currentUserId)
            {
                throw new UnauthorizedAccessException("You are not authorized to view events for this trip.");
            }

            return drivingEvents
                .OrderBy(drivingEvent => drivingEvent.OccurredAt)
                .Select(drivingEvent => drivingEvent.ToDto())
                .ToList();


        }

        public Task<List<DrivingEventResponseDto>> GetDisputedEventsAsync()
        {
            throw new NotImplementedException();
        }

        

        public Task<DrivingEventResponseDto> MarkReviewedAsync(int eventId, int managerId)
        {
            throw new NotImplementedException();
        }
        
    }
}
