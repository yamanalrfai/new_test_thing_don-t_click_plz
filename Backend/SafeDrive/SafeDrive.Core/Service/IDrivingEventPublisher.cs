using SafeDrive.Core.DTOs.DrivingEvents;

namespace SafeDrive.Core.Service
{
    public interface IDrivingEventPublisher
    {
        Task PublishNewEventAsync(DrivingEventResponseDto drivingEvent);
    }
}
