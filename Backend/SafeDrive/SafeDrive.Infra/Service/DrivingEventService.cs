using FluentValidation;
using Hangfire;
using Microsoft.Extensions.Logging;
using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.DTOs.DrivingEvents;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Enums;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Mappings;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using SafeDrive.Core.Validators;

namespace SafeDrive.Infra.Service;

public class DrivingEventService(
    IDrivingEventRepository eventRepo,
    ITripRepository tripRepo,
    IScoringService scoringService,
    INotificationService notificationService,
    IUserRepository userRepo,
    IDrivingEventPublisher publisher,
    ILogger<DrivingEventService> logger,
    IValidator<CreateDrivingEventDto>? eventValidator = null,
    IBackgroundJobClient? backgroundJobs = null,
    IAuditLogService? auditLog = null) : IDrivingEventService
{
    private static readonly TimeSpan ClockTolerance = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan DisputeWindow = TimeSpan.FromDays(7);

    public async Task<DrivingEventResponseDto> CreateAsync(int tripId, int driverId, CreateDrivingEventDto dto)
    {

        if (tripId <= 0)
            throw new FluentValidation.ValidationException("Trip ID must be greater than zero.");
        ArgumentNullException.ThrowIfNull(dto);
        await (eventValidator ?? new CreateDrivingEventDtoValidator()).ValidateAndThrowAsync(dto);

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

     await publisher.PublishNewEventAsync(response);

// FR-24: Notify the driver and Safety Managers about high-severity events.
// Notification failures must not fail an event that was already saved.
if (IsHighSeverity(saved.Severity))
{
    try
    {
        await notificationService.CreateAsync(
            trip.DriverId,
            "High-severity driving event detected",
            $"A high-severity {saved.Type} event (#{saved.Id}) was recorded on your trip.",
            $"/events/{saved.Id}");
    }
    catch (Exception ex)
    {
        logger.LogError(
            ex,
            "Could not notify driver about high-severity event {EventId}.",
            saved.Id);
    }

    try
    {
        await NotifySafetyManagersAsync(
            "High-severity driving event",
            $"{response.DriverName} had a high-severity {response.Type} event (#{response.Id}).",
            response.Id);
    }
    catch (Exception ex)
    {
        logger.LogError(
            ex,
            "Could not notify managers about high-severity event {EventId}.",
            response.Id);
    }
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
        await AuditDisputeDecisionAsync(ev, "DisputeAccepted",
            $"Dispute on event #{ev.Id} was reviewed and the event stays in the score.", managerId);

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
        await AuditDisputeDecisionAsync(ev, "DisputeDismissed",
            $"Event #{ev.Id} was dismissed and removed from the score. Note: {dto.Note.Trim()}", managerId);

        if (backgroundJobs is not null)
        {
            backgroundJobs.Enqueue<IScoringService>(service =>
                service.RecalculateTripAndDriverAsync(ev.TripId));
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
    private static bool IsHighSeverity(object? severity)
    {
        if (severity is null)
            return false;

        return string.
        Equals(severity.ToString(), 
        "High", StringComparison.OrdinalIgnoreCase);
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

    private Task AuditDisputeDecisionAsync(DrivingEvent ev, string action, string details, int managerId) =>
        auditLog?.LogAsync(action, "DrivingEvent", ev.Id, details, managerId) ?? Task.CompletedTask;

    private async Task NotifyDriverAsync(DrivingEvent ev, string title, string message)
    {
        await notificationService.CreateAsync(ev.Trip.DriverId, title, message, $"/events/{ev.Id}");
    }

    private async Task NotifySafetyManagersAsync(
    string title,
    string message,
    int eventId)
    {
        var managers = await userRepo.GetUsersByRoleAsync(
            UserRoles.SafetyManger);

        var admins = await userRepo.GetUsersByRoleAsync(
            UserRoles.Admin);

        var recipients = managers
            .Concat(admins)
            .Where(user => user.IsActive)
            .DistinctBy(user => user.Id);

        foreach (var user in recipients)
        {
            await notificationService.CreateAsync(
                user.Id,
                title,
                message,
                $"/events/{eventId}");
        }
    }

    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    public async Task<DrivingEventResponseDto> CreateAsync(int driverId, CreateDrivingEventDto dto)
    {
        var trip = await tripRepo.GetActiveTripByDriverIdAsync(driverId)
        ?? throw new ConflictException(
            "Driver has no active trip.");

        return await CreateAsync(trip.Id, driverId, dto);
    }

    public async Task<PagedResultDto<DrivingEventResponseDto>>
    GetFilteredAsync(DrivingEventFilterDto filter)
    {
        ArgumentNullException.ThrowIfNull(filter);

        await new DrivingEventFilterDtoValidator()
            .ValidateAndThrowAsync(filter);

        var page = await eventRepo.GetFilteredAsync(filter);

        return new PagedResultDto<DrivingEventResponseDto>(
            page.Items
                .Select(e => e.ToResponseDto(e.Trip))
                .ToList(),
            page.TotalCount,
            page.PageNumber,
            page.PageSize);
    }
}
