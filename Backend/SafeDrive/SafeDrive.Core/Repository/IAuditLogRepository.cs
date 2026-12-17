using SafeDrive.Core.DTOs.AuditLogs;
using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.Entities;

namespace SafeDrive.Core.Repository;

public interface IAuditLogRepository
{
    Task AddAsync(AuditLog auditLog);
    Task<AuditLog?> GetByIdAsync(int id);
    Task<PagedResultDto<AuditLog>> GetPagedAsync(AuditLogFilterDto filter);
}
