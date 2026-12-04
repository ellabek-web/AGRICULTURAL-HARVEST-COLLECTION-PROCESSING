using System.ComponentModel.DataAnnotations;

namespace HarvestProcessing.Api.Models;

/// <summary>
/// Represents one of the agricultural production groups tracked by the system.
/// </summary>
public class AgriculturalGroup
{
    public int GroupId { get; set; }

    [Required, MaxLength(20)]
    public string GroupCode { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string GroupName { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Member> Members { get; set; } = new List<Member>();
    public ICollection<HarvestRecord> HarvestRecords { get; set; } = new List<HarvestRecord>();
}
