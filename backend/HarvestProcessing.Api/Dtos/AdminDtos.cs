using System.ComponentModel.DataAnnotations;

namespace HarvestProcessing.Api.Dtos;

public record UserSummaryDto(
    int UserId,
    string Username,
    string FullName,
    bool IsActive,
    DateTime CreatedAt,
    IReadOnlyList<int> RoleIds,
    IReadOnlyList<string> Roles);

public record CreateUserRequest(
    [Required, MaxLength(80)] string Username,
    [Required, MaxLength(150)] string FullName,
    [Required, MinLength(6)] string Password,
    IReadOnlyList<int> RoleIds,
    bool IsActive = true);

public record UpdateUserRequest(
    [Required, MaxLength(150)] string FullName,
    IReadOnlyList<int> RoleIds,
    bool IsActive);

public record ResetPasswordRequest(
    [Required, MinLength(6)] string NewPassword);

public record RoleDto(
    int RoleId,
    string RoleName,
    string Description,
    IReadOnlyList<string> Permissions,
    int AssignedUserCount);

public record UpdateRolePermissionsRequest(
    IReadOnlyList<string> Permissions);

public record AuditLogDto(
    int LogId,
    int? UserId,
    string Username,
    string Action,
    string EntityName,
    string EntityId,
    string Details,
    DateTime CreatedAt);
