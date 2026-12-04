using System.Text.Json;
using HarvestProcessing.Api.Data;
using HarvestProcessing.Api.Dtos;
using HarvestProcessing.Api.Security;
using HarvestProcessing.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HarvestProcessing.Api.Controllers;

[ApiController]
[Route("api/roles")]
[Authorize]
public class RolesController(AppDbContext db, AuditService auditService) : ControllerBase
{
    [HttpGet]
    [RequirePermission(Permissions.RolesManage)]
    public async Task<ActionResult<IReadOnlyList<RoleDto>>> GetAll()
    {
        var roles = await db.Roles
            .AsNoTracking()
            .Include(r => r.UserRoles)
            .OrderBy(r => r.RoleId)
            .ToListAsync();

        var dtos = roles.Select(r => new RoleDto(
            r.RoleId,
            r.RoleName,
            r.Description,
            JsonSerializer.Deserialize<string[]>(r.PermissionsJson) ?? [],
            r.UserRoles.Count)).ToList();

        return Ok(dtos);
    }

    [HttpGet("permissions")]
    [RequirePermission(Permissions.RolesManage)]
    public ActionResult<IReadOnlyList<PermissionDefinition>> GetPermissionCatalog()
    {
        return Ok(Permissions.All);
    }

    [HttpPut("{id:int}/permissions")]
    [RequirePermission(Permissions.RolesManage)]
    public async Task<ActionResult<RoleDto>> UpdatePermissions(int id, [FromBody] UpdateRolePermissionsRequest request)
    {
        var role = await db.Roles.Include(r => r.UserRoles).FirstOrDefaultAsync(r => r.RoleId == id);
        if (role is null)
        {
            return NotFound(new { message = "Role not found." });
        }

        var validKeys = Permissions.All.Select(p => p.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var sanitized = request.Permissions
            .Where(p => validKeys.Contains(p))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(p => p)
            .ToArray();

        role.PermissionsJson = JsonSerializer.Serialize(sanitized);
        await db.SaveChangesAsync();

        var (actorId, actorName) = AuditService.GetActor(User);
        await auditService.LogAsync(actorId, actorName, "UPDATE_ROLE_PERMISSIONS", "Role", role.RoleId.ToString(),
            $"Updated permissions for '{role.RoleName}': {string.Join(", ", sanitized)}.");

        return Ok(new RoleDto(role.RoleId, role.RoleName, role.Description, sanitized, role.UserRoles.Count));
    }
}
