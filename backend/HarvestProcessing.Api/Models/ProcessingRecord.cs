using System.ComponentModel.DataAnnotations;

namespace HarvestProcessing.Api.Models;

/// <summary>
/// Cleaning and sorting batch linked to a harvest record, including permanent rejection/disposal details.
/// </summary>
public class ProcessingRecord
{
    public int ProcessingId { get; set; }

    [Required, MaxLength(40)]
    public string ProcessingRef { get; set; } = string.Empty;

    public int HarvestId { get; set; }
    public HarvestRecord Harvest { get; set; } = null!;

    public int RecordedByUserId { get; set; }
    public User RecordedByUser { get; set; } = null!;

    public DateOnly ProcessingDate { get; set; }
    public decimal CleanKg { get; set; }
    public decimal RejectedKg { get; set; }

    [MaxLength(300)]
    public string? RejectionReason { get; set; }

    public bool IsDiscarded { get; set; }
    public DateOnly? DisposalDate { get; set; }

    [MaxLength(500)]
    public string? DisposalNotes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
