using System.Security.Claims;
using System.Text.Json;
using HarvestProcessing.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace HarvestProcessing.Api.Security;

/// <summary>
/// Enforces live role-based permissions stored in the database for each endpoint.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public class RequirePermissionAttribute(string permission) : Attribute, IAsyncAuthorizationFilter
{
    public string Permission { get; } = permission;

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var userPrincipal = context.HttpContext.User;
        if (userPrincipal.Identity?.IsAuthenticated != true)
        {
            context.Result = new UnauthorizedObjectResult(new { message = "Authentication required." });
            return;
        }

        var userIdRaw = userPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdRaw, out var userId))
        {
            context.Result = new UnauthorizedObjectResult(new { message = "Invalid user token." });
            return;
        }

        var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
        var user = await db.Users
            .AsNoTracking()
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.UserId == userId);

        if (user is null || !user.IsActive)
        {
            context.Result = new ObjectResult(new { message = "Account is inactive or no longer exists." })
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
            return;
        }

        var grantedPermissions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var ur in user.UserRoles)
        {
            var perms = JsonSerializer.Deserialize<string[]>(ur.Role.PermissionsJson) ?? [];
            foreach (var p in perms)
            {
                grantedPermissions.Add(p);
            }
        }

        if (!grantedPermissions.Contains(Permission))
        {
            context.Result = new ObjectResult(new
            {
                message = $"Forbidden: missing required permission '{Permission}'."
            })
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }
    }
}
