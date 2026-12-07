using SafeDrive.Core.DTOs.DrivingEvents;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;

namespace SafeDrive.Infra.Service;

public class DrivingEventDisputeService(
    IDrivingEventRepository eventRepository,
    INotificationRepository notificationRepository,
    IUserRepository userRepository) : IDrivingEventDisputeService
{
    public async Task<DrivingEventResponseDto> DisputeAsync(int eventId, int driverId, DisputeEventDto dto)
    {
        var drivingEvent = await eventRepository.GetByIdAsync(eventId)
            ?? throw new NotFoundException($"Driving event {eventId} was not found.");

        if (drivingEvent.Trip.DriverId != driverId)
            throw new UnauthorizedAccessException("You can only dispute events from your own trips.");

        var now = DateTime.UtcNow;
        if (drivingEvent.OccurredAt > now || drivingEvent.OccurredAt < now.AddDays(-7))
            throw new ArgumentException("A driving event can only be disputed within 7 days of occurring.");
        if (drivingEvent.ReviewStatus is not (EventReviewStatus.New or EventReviewStatus.Reviewed))
            throw new ArgumentException("Only new or reviewed events can be disputed.");
        if (string.IsNullOrWhiteSpace(dto.Reason) || dto.Reason.Trim().Length is < 5 or > 500)
            throw new ArgumentException("Dispute reason must be between 5 and 500 characters.");

        drivingEvent.ReviewStatus = EventReviewStatus.Disputed;
        drivingEvent.DisputeReason = dto.Reason.Trim();
        await eventRepository.UpdateAsync(drivingEvent);

        var managers = await userRepository.GetUsersByRoleAsync("SafetyManager");
        var driverName = drivingEvent.Trip.Driver?.FullName ?? "A driver";
        foreach (var manager in managers.Where(m => m.IsActive))
        {
            await notificationRepository.CreateAsync(new Notification
            {
                UserId = manager.Id,
                Title = "Driving event disputed",
                Message = $"{driverName} disputed driving event #{drivingEvent.Id}.",
                Link = $"/driving-events/{drivingEvent.Id}",
                CreatedAt = DateTime.UtcNow
            });
        }

        return ToResponse(drivingEvent);
    }

    public async Task<List<DrivingEventDetailsDto>> GetDisputedEventsAsync() =>
        (await eventRepository.GetDisputedEventsAsync()).Select(drivingEvent => new DrivingEventDetailsDto(
            drivingEvent.Id,
            drivingEvent.TripId,
            drivingEvent.Trip.DriverId,
            drivingEvent.Trip.Driver?.FullName ?? string.Empty,
            drivingEvent.Type,
            drivingEvent.Severity,
            drivingEvent.SpeedKmh,
            drivingEvent.Latitude,
            drivingEvent.Longitude,
            drivingEvent.OccurredAt,
            drivingEvent.ReviewStatus,
            drivingEvent.DisputeReason,
            drivingEvent.ReviewNote,
            drivingEvent.ReviewedById,
            drivingEvent.ReviewedBy?.FullName,
            drivingEvent.ReviewedAt)).ToList();

    private static DrivingEventResponseDto ToResponse(DrivingEvent drivingEvent) => new(
        drivingEvent.Id,
        drivingEvent.TripId,
        drivingEvent.Trip.DriverId,
        drivingEvent.Trip.Driver?.FullName ?? string.Empty,
        drivingEvent.Type,
        drivingEvent.Severity,
        drivingEvent.Severity == SeverityLevel.High,
        drivingEvent.SpeedKmh,
        drivingEvent.Latitude,
        drivingEvent.Longitude,
        drivingEvent.OccurredAt,
        drivingEvent.ReviewStatus);
}
