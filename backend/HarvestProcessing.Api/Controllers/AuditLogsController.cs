using HarvestProcessing.Api.Data;
using HarvestProcessing.Api.Dtos;
using HarvestProcessing.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HarvestProcessing.Api.Controllers;

[ApiController]
[Route("api/audit-logs")]
[Authorize]
public class AuditLogsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    [RequirePermission(Permissions.AuditView)]
    public async Task<ActionResult<IReadOnlyList<AuditLogDto>>> GetAll(
        [FromQuery] string? action,
        [FromQuery] string? entityName,
        [FromQuery] string? username,
        [FromQuery] int limit = 200)
    {
        var query = db.AuditLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(action))
        {
            query = query.Where(a => a.Action.ToLower().Contains(action.Trim().ToLower()));
        }

        if (!string.IsNullOrWhiteSpace(entityName))
        {
            query = query.Where(a => a.EntityName.ToLower() == entityName.Trim().ToLower());
        }

        if (!string.IsNullOrWhiteSpace(username))
        {
            query = query.Where(a => a.Username.ToLower().Contains(username.Trim().ToLower()));
        }

        var safeLimit = Math.Clamp(limit, 1, 500);
        var logs = await query
            .OrderByDescending(a => a.CreatedAt)
            .ThenByDescending(a => a.LogId)
            .Take(safeLimit)
            .Select(a => new AuditLogDto(
                a.LogId,
                a.UserId,
                a.Username,
                a.Action,
                a.EntityName,
                a.EntityId,
                a.Details,
                a.CreatedAt))
            .ToListAsync();

        return Ok(logs);
    }
}
