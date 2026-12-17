using Microsoft.Extensions.Logging;
using SafeDrive.Core.DTOs.AuditLogs;
using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Exceptions;
using SafeDrive.Core.Repository;
using SafeDrive.Core.Service;

namespace SafeDrive.Infra.Service;

public class AuditLogService(
    IAuditLogRepository repository,
    ICurrentUserAccessor currentUser,
    ILogger<AuditLogService> logger) : IAuditLogService
{
    private const int MaxDetailsLength = 2000;

    public async Task LogAsync(
        string action, string entityType, int entityId, string details, int? userId = null)
    {
        try
        {
            await repository.AddAsync(new AuditLog
            {
                UserId = userId ?? currentUser.UserId,
                Action = action,
                EntityType = entityType,
                EntityId = entityId,
                Details = details.Length > MaxDetailsLength ? details[..MaxDetailsLength] : details,
                Timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex,
                "Could not write audit log {Action} for {EntityType} {EntityId}.",
                action, entityType, entityId);
        }
    }

    public async Task<AuditLogResponseDto> GetByIdAsync(int id)
    {
        var log = await repository.GetByIdAsync(id)
            ?? throw new NotFoundException($"Audit log {id} was not found.");
        return ToDto(log);
    }

    public async Task<PagedResultDto<AuditLogResponseDto>> GetPagedAsync(AuditLogFilterDto filter)
    {
        var normalized = filter with
        {
            From = ToUtc(filter.From),
            To = ToUtc(filter.To),
            PageNumber = Math.Clamp(filter.PageNumber, 1, 1_000_000),
            PageSize = Math.Clamp(filter.PageSize, 1, 100)
        };

        if (normalized.From > normalized.To)
            throw new ArgumentException("'From' must not be later than 'To'.");

        var page = await repository.GetPagedAsync(normalized);
        return new PagedResultDto<AuditLogResponseDto>(
            page.Items.Select(ToDto).ToList(), page.TotalCount, page.PageNumber, page.PageSize);
    }

    private static AuditLogResponseDto ToDto(AuditLog log) => new(
        log.Id, log.UserId, log.User?.FullName, log.Action,
        log.EntityType, log.EntityId, log.Details, log.Timestamp);

    // PostgreSQL "timestamp with time zone" only accepts UTC values.
    private static DateTime? ToUtc(DateTime? value) => value?.Kind switch
    {
        null => null,
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.Value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)
    };
}
