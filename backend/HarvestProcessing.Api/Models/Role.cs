using System.ComponentModel.DataAnnotations;

namespace HarvestProcessing.Api.Models;

/// <summary>
/// System role with configurable permissions JSON.
/// </summary>
public class Role
{
    public int RoleId { get; set; }

    [Required, MaxLength(80)]
    public string RoleName { get; set; } = string.Empty;

    [MaxLength(300)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public string PermissionsJson { get; set; } = "[]";

    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}

/// <summary>
/// Join entity mapping users to assigned roles.
/// </summary>
public class UserRole
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int RoleId { get; set; }
    public Role Role { get; set; } = null!;
}
