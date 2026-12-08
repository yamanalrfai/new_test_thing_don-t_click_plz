using Microsoft.Extensions.Logging;
using SafeDrive.Core.DTOs.DrivingEvents;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Mappings;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;

namespace SafeDrive.Infra.Service;

public class DrivingEventService(
    IDrivingEventRepository eventRepo,
    ITripRepository tripRepo,
    IScoringService scoringService,
    INotificationService notificationService,
    IUserRepository userRepo,
    IDrivingEventPublisher publisher,
    ILogger<DrivingEventService> logger) : IDrivingEventService
{
    private static readonly TimeSpan ClockTolerance = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan DisputeWindow = TimeSpan.FromDays(7);

    public async Task<DrivingEventResponseDto> CreateAsync(int tripId, int driverId, CreateDrivingEventDto dto)
    {
        var trip = await tripRepo.GetByIdWithDriverAsync(tripId)
            ?? throw new NotFoundException($"Trip {tripId} was not found.");

        if (trip.DriverId != driverId)
            throw new ForbiddenException("You can only send events to your own trips.");

        if (trip.Status != TripStatus.InProgress)
            throw new ConflictException("Events can only be sent to an in-progress trip.");

        var occurredAt = ToUtc(dto.OccurredAt);
        if (occurredAt < trip.StartedAt - ClockTolerance)
            throw new ArgumentException("Event time cannot be before the trip started.");

        var saved = await eventRepo.CreateAsync(new DrivingEvent
        {
            TripId = trip.Id,
            Type = dto.Type,
            Severity = dto.Severity,
            SpeedKmh = dto.SpeedKmh,
            Latitude = dto.Latitude,
            Longitude = dto.Longitude,
            OccurredAt = occurredAt,
            ReviewStatus = EventReviewStatus.New
        });

        var response = saved.ToResponseDto(trip);

        try
        {
            await publisher.PublishNewEventAsync(response);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to publish driving event {EventId} to live monitoring.", saved.Id);
        }

        return response;
    }

    public async Task<DrivingEventResponseDto> GetByIdAsync(int eventId, int currentUserId, bool canViewAll)
    {
        var ev = await LoadWithTripAsync(eventId);
        EnsureCanView(ev, currentUserId, canViewAll);
        return ev.ToResponseDto(ev.Trip);
    }

    public async Task<List<DrivingEventResponseDto>> GetByTripIdAsync(int tripId, int currentUserId, bool canViewAll)
    {
        var trip = await tripRepo.GetByIdWithDriverAsync(tripId)
            ?? throw new NotFoundException($"Trip {tripId} was not found.");

        if (!canViewAll && trip.DriverId != currentUserId)
            throw new ForbiddenException("You can only view events of your own trips.");

        var events = await eventRepo.GetByTripIdAsync(tripId);
        return events.Select(e => e.ToResponseDto(trip)).ToList();
    }

    // ===================== [Yaman - FR-20] Dispute =====================
    public async Task<DrivingEventResponseDto> DisputeAsync(int eventId, int driverId, DisputeEventDto dto)
    {
        var ev = await LoadWithTripAsync(eventId);

        if (ev.Trip.DriverId != driverId)
            throw new ForbiddenException("You can only dispute your own events.");

        if (ev.ReviewStatus == EventReviewStatus.Disputed)
            throw new ConflictException("This event has already been disputed.");

        if (ev.ReviewStatus is not (EventReviewStatus.New or EventReviewStatus.Reviewed))
            throw new ConflictException($"An event with status {ev.ReviewStatus} cannot be disputed.");

        if (DateTime.UtcNow - ev.OccurredAt > DisputeWindow)
            throw new ArgumentException("Disputes are only allowed within 7 days of the event.");

        if (string.IsNullOrWhiteSpace(dto.Reason))
            throw new ArgumentException("A dispute reason is required.");

        ev.ReviewStatus = EventReviewStatus.Disputed;
        ev.DisputeReason = dto.Reason.Trim();
        await eventRepo.UpdateAsync(ev);

        await NotifySafetyManagersAsync(
            "Driving event disputed",
            $"{ev.Trip.Driver?.FullName} disputed event #{ev.Id}.",
            ev.Id);

        return ev.ToResponseDto(ev.Trip);
    }

    public async Task<DrivingEventResponseDto> MarkReviewedAsync(int eventId, int managerId)
    {
        var ev = await LoadWithTripAsync(eventId);

        if (ev.ReviewStatus != EventReviewStatus.New)
            throw new ArgumentException("Only a New event can be marked as Reviewed.");

        StampReview(ev, EventReviewStatus.Reviewed, managerId, note: null);
        await eventRepo.UpdateAsync(ev);

        return ev.ToResponseDto(ev.Trip);
    }

    public async Task<DrivingEventResponseDto> AcceptAsync(int eventId, int managerId)
    {
        var ev = await LoadWithTripAsync(eventId);

        if (ev.ReviewStatus != EventReviewStatus.Disputed)
            throw new ArgumentException("Only a Disputed event can be accepted.");

        StampReview(ev, EventReviewStatus.Accepted, managerId, note: null);
        await eventRepo.UpdateAsync(ev);

        await NotifyDriverAsync(ev, "Dispute accepted",
            $"Your dispute on event #{ev.Id} was reviewed and the event stays in your score.");

        return ev.ToResponseDto(ev.Trip);
    }

    public async Task<DrivingEventResponseDto> DismissAsync(int eventId, int managerId, DismissEventDto dto)
    {
        var ev = await LoadWithTripAsync(eventId);

        if (ev.ReviewStatus != EventReviewStatus.Disputed)
            throw new ArgumentException("Only a Disputed event can be dismissed.");

        if (string.IsNullOrWhiteSpace(dto.Note))
            throw new ArgumentException("A note is required when dismissing an event.");

        StampReview(ev, EventReviewStatus.Dismissed, managerId, dto.Note.Trim());
        await eventRepo.UpdateAsync(ev);

        try
        {
            await scoringService.RecalculateTripAndDriverAsync(ev.TripId);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Score recalculation failed after dismissing event {EventId}.", ev.Id);
        }

        await NotifyDriverAsync(ev, "Dispute dismissed",
            $"Your dispute on event #{ev.Id} was accepted: the event was removed from your score.");

        return ev.ToResponseDto(ev.Trip);
    }

    public async Task<List<DrivingEventResponseDto>> GetDisputedEventsAsync()
    {
        var events = await eventRepo.GetByReviewStatusAsync(EventReviewStatus.Disputed);
        return events.Select(e => e.ToResponseDto(e.Trip)).ToList();
    }

    private async Task<DrivingEvent> LoadWithTripAsync(int eventId) =>
        await eventRepo.GetWithTripAsync(eventId)
            ?? throw new NotFoundException($"Driving event {eventId} was not found.");

    private static void EnsureCanView(DrivingEvent ev, int currentUserId, bool canViewAll)
    {
        if (!canViewAll && ev.Trip.DriverId != currentUserId)
            throw new ForbiddenException("You can only view your own events.");
    }

    private static void StampReview(DrivingEvent ev, EventReviewStatus status, int managerId, string? note)
    {
        ev.ReviewStatus = status;
        ev.ReviewedById = managerId;
        ev.ReviewedAt = DateTime.UtcNow;
        if (note is not null)
            ev.ReviewNote = note;
    }

    private async Task NotifyDriverAsync(DrivingEvent ev, string title, string message)
    {
        try
        {
            await notificationService.CreateAsync(ev.Trip.DriverId, title, message, $"/events/{ev.Id}");
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to notify driver {DriverId} about event {EventId}.", ev.Trip.DriverId, ev.Id);
        }
    }

    private async Task NotifySafetyManagersAsync(string title, string message, int eventId)
    {
        try
        {
            var managers = await userRepo.GetUsersByRoleAsync(UserRoles.SafetyManger);
            foreach (var manager in managers)
                await notificationService.CreateAsync(manager.Id, title, message, $"/events/{eventId}");
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to notify safety managers about event {EventId}.", eventId);
        }
    }

    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    public Task<DrivingEventResponseDto> CreateAsync(int driverId, CreateDrivingEventDto dto)
    {
        throw new NotImplementedException();
    }
}
