using System.Security.Claims;
using HarvestProcessing.Api.Data;
using HarvestProcessing.Api.Models;

namespace HarvestProcessing.Api.Services;

/// <summary>
/// Persists audit trail records for accountability and change tracking (BR-10, Section 3.8).
/// </summary>
public class AuditService(AppDbContext db)
{
    public async Task LogAsync(
        int? userId,
        string username,
        string action,
        string entityName,
        string entityId,
        string details)
    {
        db.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            Username = username,
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            Details = details,
            CreatedAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
    }

    public static (int UserId, string Username) GetActor(ClaimsPrincipal user)
    {
        var idStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
        _ = int.TryParse(idStr, out var userId);
        var username = user.Identity?.Name ?? "unknown";
        return (userId, username);
    }
}
