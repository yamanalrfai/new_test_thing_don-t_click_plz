using SafeDrive.Core.DTOs.AuditLogs;
using SafeDrive.Core.DTOs.Common;

namespace SafeDrive.Core.Service;

public interface IAuditLogService
{
    /// Records an action. Never throws, so auditing cannot fail the audited operation.
    /// When userId is omitted, the authenticated user is recorded.
    Task LogAsync(string action, string entityType, int entityId, string details, int? userId = null);

    Task<AuditLogResponseDto> GetByIdAsync(int id);
    Task<PagedResultDto<AuditLogResponseDto>> GetPagedAsync(AuditLogFilterDto filter);
}
