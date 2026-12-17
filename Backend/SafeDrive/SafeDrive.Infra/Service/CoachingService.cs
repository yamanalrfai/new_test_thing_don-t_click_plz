using SafeDrive.Core.DTOs.Coaching;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Mappings;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;
using SafeDrive.Core.Enums;

namespace SafeDrive.Infra.Service;

public class CoachingService(
    ICoachingSessionRepository repository,
    INotificationRepository notificationRepository,
    IUserRepository userRepository,
    IAuditLogService? auditLog = null) : ICoachingService
{
    public async Task<CoachingResponseDto> ScheduleAsync(int managerId, ScheduleCoachingDto dto)
    {
        ValidateFutureUtc(dto.ScheduledAt, "ScheduledAt");
        if (string.IsNullOrWhiteSpace(dto.Topic) || dto.Topic.Length > 200)
            throw new ArgumentException("Topic is required and must be 200 characters or fewer.");
        if (dto.DrivingEventIds is null || dto.DrivingEventIds.Count == 0 ||
            dto.DrivingEventIds.Distinct().Count() != dto.DrivingEventIds.Count)
            throw new ArgumentException("Provide at least one unique driving event.");

        var driver = await userRepository.GetUserByIdAsync(dto.DriverId)
            ?? throw new NotFoundException($"Driver {dto.DriverId} was not found.");
        if (!string.Equals(driver.Role?.Name, "Driver", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Coaching sessions can only be scheduled for drivers.");
        if (!driver.IsActive)
            throw new ArgumentException("Coaching sessions cannot be scheduled for a deactivated driver.");

        var events = await repository.GetDriverEventsAsync(dto.DriverId, dto.DrivingEventIds);
        if (events.Count != dto.DrivingEventIds.Count)
            throw new ArgumentException("Every linked event must belong to the selected driver.");

        var session = await repository.CreateAsync(new CoachingSession
        {
            DriverId = dto.DriverId,
            ManagerId = managerId,
            ScheduledAt = dto.ScheduledAt,
            Topic = dto.Topic.Trim(),
            Status = CoachingStatus.Scheduled,
            CoachingSessionEvents = events.Select(drivingEvent => new CoachingSessionEvent
            {
                DrivingEvent = drivingEvent
            }).ToList()
        });

        await AuditAsync("CoachingScheduled", session.Id,
            $"Scheduled for driver #{dto.DriverId} at {session.ScheduledAt:u}. Topic: {session.Topic}", managerId);
        await NotifyDriverAsync(dto.DriverId, "Coaching session scheduled",
            $"A coaching session about {session.Topic} was scheduled for {session.ScheduledAt:u}.", session.Id);
        return session.ToDto();
    }

    public async Task<CoachingResponseDto?> GetByIdAsync(int id, int currentUserId, bool canViewAll)
    {
        var session = await repository.GetByIdAsync(id);
        if (session is null || (!canViewAll && session.DriverId != currentUserId))
            return null;
        return session.ToDto();
    }

    public async Task<List<CoachingResponseDto>> GetAllAsync() =>
        (await repository.GetAllAsync()).Select(session => session.ToDto()).ToList();

    public async Task<List<CoachingResponseDto>> GetByDriverIdAsync(int driverId) =>
        (await repository.GetByDriverIdAsync(driverId)).Select(session => session.ToDto()).ToList();

    public async Task<CoachingResponseDto> RescheduleAsync(int id, RescheduleCoachingDto dto)
    {
        ValidateFutureUtc(dto.ScheduledAt, "New scheduled date");
        var session = await GetScheduledSessionAsync(id, "rescheduled");
        var previousDate = session.ScheduledAt;
        session.ScheduledAt = dto.ScheduledAt;
        await repository.UpdateAsync(session);
        await AuditAsync("CoachingRescheduled", id, $"Moved from {previousDate:u} to {session.ScheduledAt:u}.");
        await NotifyDriverAsync(session.DriverId, "Coaching session rescheduled",
            $"Your coaching session about {session.Topic} was moved to {session.ScheduledAt:u}.", session.Id);
        return session.ToDto();
    }

    public async Task<CoachingResponseDto> CompleteAsync(int id, CompleteCoachingDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Notes) || dto.Notes.Length > 2000)
            throw new ArgumentException("Completion notes are required and must be 2000 characters or fewer.");

        var session = await GetScheduledSessionAsync(id, "completed");
        EnsureSessionTimeHasPassed(session);
        session.Status = CoachingStatus.Completed;
        session.Notes = dto.Notes.Trim();
        await repository.UpdateAsync(session);
        await AuditAsync("CoachingCompleted", id, $"Session for driver #{session.DriverId} was completed.");
        return session.ToDto();
    }

    public async Task<CoachingResponseDto> MarkMissedAsync(int id)
    {
        var session = await GetScheduledSessionAsync(id, "marked missed");
        EnsureSessionTimeHasPassed(session);
        session.Status = CoachingStatus.Missed;
        await repository.UpdateAsync(session);
        await AuditAsync("CoachingMissed", id, $"Session for driver #{session.DriverId} was marked missed.");
        return session.ToDto();
    }

    private Task AuditAsync(string action, int sessionId, string details, int? userId = null) =>
        auditLog?.LogAsync(action, "CoachingSession", sessionId, details, userId) ?? Task.CompletedTask;

    private async Task<CoachingSession> GetScheduledSessionAsync(int id, string action)
    {
        var session = await repository.GetByIdAsync(id)
            ?? throw new NotFoundException($"Coaching session {id} was not found.");
        if (session.Status != CoachingStatus.Scheduled)
            throw new ArgumentException($"Only a scheduled coaching session can be {action}.");
        return session;
    }

    private static void ValidateFutureUtc(DateTime scheduledAt, string fieldName)
    {
        if (scheduledAt.Kind != DateTimeKind.Utc || scheduledAt <= DateTime.UtcNow)
            throw new ArgumentException($"{fieldName} must be a future UTC date.");
    }

    private static void EnsureSessionTimeHasPassed(CoachingSession session)
    {
        if (session.ScheduledAt > DateTime.UtcNow)
            throw new ArgumentException("A coaching session can be completed or marked missed after its scheduled time.");
    }

    private Task<Notification> NotifyDriverAsync(int driverId, string title, string message, int sessionId) =>
        notificationRepository.CreateAsync(NotificationMappings.ToEntity(
            driverId, title, message, $"/coaching/{sessionId}"));
}
