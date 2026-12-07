using SafeDrive.Core.DTOs.DrivingEvents;

namespace SafeDrive.Core.Service;

public interface IDrivingEventDisputeService
{
    Task<DrivingEventResponseDto> DisputeAsync(int eventId, int driverId, DisputeEventDto dto);
    Task<List<DrivingEventDetailsDto>> GetDisputedEventsAsync();
}
