using Microsoft.EntityFrameworkCore;
using SafeDrive.Core.DTOs.AuditLogs;
using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.Entities;
using SafeDrive.Core.Repository;
using SafeDrive.Infra.Data;

namespace SafeDrive.Infra.Repository;

public class AuditLogRepository(AppDbContext db) : IAuditLogRepository
{
    public async Task AddAsync(AuditLog auditLog)
    {
        var entry = db.Set<AuditLog>().Add(auditLog);
        try
        {
            await db.SaveChangesAsync();
        }
        catch
        {
            // The context is shared with the rest of the request: a failed entry
            // must not stay tracked and break a later SaveChanges.
            entry.State = EntityState.Detached;
            throw;
        }
    }

    public Task<AuditLog?> GetByIdAsync(int id) =>
        db.Set<AuditLog>()
            .AsNoTracking()
            .Include(a => a.User)
            .FirstOrDefaultAsync(a => a.Id == id);

    public async Task<PagedResultDto<AuditLog>> GetPagedAsync(AuditLogFilterDto filter)
    {
        var query = db.Set<AuditLog>().AsNoTracking();

        if (filter.UserId is not null)
            query = query.Where(a => a.UserId == filter.UserId);
        if (!string.IsNullOrWhiteSpace(filter.Action))
        {
            var action = filter.Action.Trim().ToLower();
            query = query.Where(a => a.Action.ToLower() == action);
        }
        if (!string.IsNullOrWhiteSpace(filter.EntityType))
        {
            var entityType = filter.EntityType.Trim().ToLower();
            query = query.Where(a => a.EntityType.ToLower() == entityType);
        }
        if (filter.EntityId is not null)
            query = query.Where(a => a.EntityId == filter.EntityId);
        if (filter.From is not null)
            query = query.Where(a => a.Timestamp >= filter.From);
        if (filter.To is not null)
            query = query.Where(a => a.Timestamp <= filter.To);
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLower();
            query = query.Where(a =>
                a.Action.ToLower().Contains(term) ||
                a.EntityType.ToLower().Contains(term) ||
                a.Details.ToLower().Contains(term) ||
                (a.User != null && a.User.FullName.ToLower().Contains(term)));
        }

        var total = await query.CountAsync();
        var items = await query
            .Include(a => a.User)
            .OrderByDescending(a => a.Timestamp)
            .ThenByDescending(a => a.Id)
            .Skip((filter.PageNumber - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync();

        return new PagedResultDto<AuditLog>(items, total, filter.PageNumber, filter.PageSize);
    }
}
