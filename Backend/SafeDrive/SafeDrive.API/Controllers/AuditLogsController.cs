using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeDrive.Core.DTOs.AuditLogs;
using SafeDrive.Core.DTOs.Common;
using SafeDrive.Core.Entities.User;
using SafeDrive.Core.Service;

namespace SafeDrive.API.Controllers;

[ApiController]
[Route("api/audit-logs")]
[Authorize(Roles = UserRoles.Admin)]
public class AuditLogsController(IAuditLogService service) : ControllerBase
{
    /// <summary>
    /// Gets audit log entries, newest first, with filtering, searching and pagination (Admin only).
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<PagedResultDto<AuditLogResponseDto>>> GetAll(
        [FromQuery] AuditLogFilterDto filter)
        => Ok(await service.GetPagedAsync(filter));

    /// <summary>
    /// Gets one audit log entry by ID (Admin only).
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<AuditLogResponseDto>> GetById(int id)
        => Ok(await service.GetByIdAsync(id));
}
