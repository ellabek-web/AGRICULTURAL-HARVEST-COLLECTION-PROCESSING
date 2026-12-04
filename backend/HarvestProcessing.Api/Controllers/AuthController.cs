using System.Security.Claims;
using System.Text.Json;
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
[Route("api/auth")]
public class AuthController(
    AppDbContext db,
    JwtTokenService tokenService,
    AuditService auditService) : ControllerBase
{
    private readonly PasswordHasher<User> _hasher = new();

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
    {
        var normalized = request.Username.Trim().ToLowerInvariant();
        var user = await db.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Username.ToLower() == normalized);

        if (user is null)
        {
            return Unauthorized(new { message = "Invalid username or password." });
        }

        if (!user.IsActive)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "User account is deactivated. Contact System Administrator." });
        }

        var verify = _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verify == PasswordVerificationResult.Failed)
        {
            return Unauthorized(new { message = "Invalid username or password." });
        }

        var profile = BuildProfile(user);
        var token = tokenService.CreateToken(user, profile.Roles);

        await auditService.LogAsync(
            user.UserId,
            user.Username,
            "LOGIN",
            "User",
            user.UserId.ToString(),
            $"User '{user.Username}' signed in.");

        return Ok(new LoginResponse(token, profile));
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UserProfileDto>> Me()
    {
        var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(idStr, out var userId))
        {
            return Unauthorized();
        }

        var user = await db.Users
            .AsNoTracking()
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.UserId == userId);

        if (user is null || !user.IsActive)
        {
            return Unauthorized();
        }

        return Ok(BuildProfile(user));
    }

    private static UserProfileDto BuildProfile(User user)
    {
        var roles = user.UserRoles.Select(ur => ur.Role.RoleName).OrderBy(r => r).ToList();
        var permissions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var ur in user.UserRoles)
        {
            var rolePerms = JsonSerializer.Deserialize<string[]>(ur.Role.PermissionsJson) ?? [];
            foreach (var p in rolePerms)
            {
                permissions.Add(p);
            }
        }

        return new UserProfileDto(
            user.UserId,
            user.Username,
            user.FullName,
            user.IsActive,
            roles,
            permissions.OrderBy(p => p).ToList());
    }
}
