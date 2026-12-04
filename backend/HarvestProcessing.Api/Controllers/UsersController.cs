using HarvestProcessing.Api.Data;
using HarvestProcessing.Api.Dtos;
using HarvestProcessing.Api.Models;
using HarvestProcessing.Api.Security;
using HarvestProcessing.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HarvestProcessing.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public class UsersController(AppDbContext db, AuditService auditService) : ControllerBase
{
    private readonly PasswordHasher<User> _hasher = new();

    [HttpGet]
    [RequirePermission(Permissions.UsersManage)]
    public async Task<ActionResult<IReadOnlyList<UserSummaryDto>>> GetAll()
    {
        var users = await db.Users
            .AsNoTracking()
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .OrderBy(u => u.Username)
            .ToListAsync();

        var dtos = users.Select(u => new UserSummaryDto(
            u.UserId,
            u.Username,
            u.FullName,
            u.IsActive,
            u.CreatedAt,
            u.UserRoles.Select(ur => ur.RoleId).ToList(),
            u.UserRoles.Select(ur => ur.Role.RoleName).OrderBy(r => r).ToList())).ToList();

        return Ok(dtos);
    }

    [HttpPost]
    [RequirePermission(Permissions.UsersManage)]
    public async Task<ActionResult<UserSummaryDto>> Create([FromBody] CreateUserRequest request)
    {
        var username = request.Username.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Username.ToLower() == username))
        {
            return Conflict(new { message = "Username already exists." });
        }

        var roleIds = request.RoleIds.Distinct().ToList();
        var roles = await db.Roles.Where(r => roleIds.Contains(r.RoleId)).ToListAsync();
        if (roles.Count == 0)
        {
            return BadRequest(new { message = "At least one valid role must be assigned." });
        }

        var user = new User
        {
            Username = username,
            FullName = request.FullName.Trim(),
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        user.PasswordHash = _hasher.HashPassword(user, request.Password);

        db.Users.Add(user);
        await db.SaveChangesAsync();

        foreach (var r in roles)
        {
            db.UserRoles.Add(new UserRole { UserId = user.UserId, RoleId = r.RoleId });
        }
        await db.SaveChangesAsync();

        var (actorId, actorName) = AuditService.GetActor(User);
        await auditService.LogAsync(actorId, actorName, "CREATE_USER", "User", user.UserId.ToString(),
            $"Created user '{user.Username}' with roles: {string.Join(", ", roles.Select(r => r.RoleName))}.");

        return Ok(new UserSummaryDto(
            user.UserId,
            user.Username,
            user.FullName,
            user.IsActive,
            user.CreatedAt,
            roles.Select(r => r.RoleId).ToList(),
            roles.Select(r => r.RoleName).OrderBy(n => n).ToList()));
    }

    [HttpPut("{id:int}")]
    [RequirePermission(Permissions.UsersManage)]
    public async Task<ActionResult<UserSummaryDto>> Update(int id, [FromBody] UpdateUserRequest request)
    {
        var user = await db.Users
            .Include(u => u.UserRoles)
            .FirstOrDefaultAsync(u => u.UserId == id);
        if (user is null)
        {
            return NotFound(new { message = "User not found." });
        }

        var roleIds = request.RoleIds.Distinct().ToList();
        var roles = await db.Roles.Where(r => roleIds.Contains(r.RoleId)).ToListAsync();
        if (roles.Count == 0)
        {
            return BadRequest(new { message = "At least one valid role must be assigned." });
        }

        user.FullName = request.FullName.Trim();
        user.IsActive = request.IsActive;
        user.UpdatedAt = DateTime.UtcNow;

        db.UserRoles.RemoveRange(user.UserRoles);
        foreach (var r in roles)
        {
            db.UserRoles.Add(new UserRole { UserId = user.UserId, RoleId = r.RoleId });
        }
        await db.SaveChangesAsync();

        var (actorId, actorName) = AuditService.GetActor(User);
        await auditService.LogAsync(actorId, actorName, "UPDATE_USER", "User", user.UserId.ToString(),
            $"Updated user '{user.Username}': IsActive={user.IsActive}, Roles=[{string.Join(", ", roles.Select(r => r.RoleName))}].");

        return Ok(new UserSummaryDto(
            user.UserId,
            user.Username,
            user.FullName,
            user.IsActive,
            user.CreatedAt,
            roles.Select(r => r.RoleId).ToList(),
            roles.Select(r => r.RoleName).OrderBy(n => n).ToList()));
    }

    [HttpPost("{id:int}/reset-password")]
    [RequirePermission(Permissions.UsersManage)]
    public async Task<IActionResult> ResetPassword(int id, [FromBody] ResetPasswordRequest request)
    {
        var user = await db.Users.FindAsync(id);
        if (user is null)
        {
            return NotFound(new { message = "User not found." });
        }

        user.PasswordHash = _hasher.HashPassword(user, request.NewPassword);
        user.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        var (actorId, actorName) = AuditService.GetActor(User);
        await auditService.LogAsync(actorId, actorName, "RESET_PASSWORD", "User", user.UserId.ToString(),
            $"Reset password for user '{user.Username}'.");

        return NoContent();
    }
}
