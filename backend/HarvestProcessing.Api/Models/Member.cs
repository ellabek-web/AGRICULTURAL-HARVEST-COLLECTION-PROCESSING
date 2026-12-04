using System.ComponentModel.DataAnnotations;

namespace HarvestProcessing.Api.Models;

/// <summary>
/// Represents a member belonging to an agricultural group (roster only; no individual productivity).
/// </summary>
public class Member
{
    public int MemberId { get; set; }
    public int GroupId { get; set; }

    [Required, MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(30)]
    public string MemberCode { get; set; } = string.Empty;

    [MaxLength(30)]
    public string Phone { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public AgriculturalGroup Group { get; set; } = null!;
}
