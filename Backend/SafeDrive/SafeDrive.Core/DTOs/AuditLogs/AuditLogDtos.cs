namespace SafeDrive.Core.DTOs.AuditLogs;

public record AuditLogResponseDto(
    int Id,
    int? UserId,
    string? UserName,
    string Action,
    string EntityType,
    int EntityId,
    string Details,
    DateTime Timestamp);

public record AuditLogFilterDto(
    string? Search = null,
    int? UserId = null,
    string? Action = null,
    string? EntityType = null,
    int? EntityId = null,
    DateTime? From = null,
    DateTime? To = null,
    int PageNumber = 1,
    int PageSize = 10);
