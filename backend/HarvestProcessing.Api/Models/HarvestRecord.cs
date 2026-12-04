using System.ComponentModel.DataAnnotations;

namespace HarvestProcessing.Api.Models;

/// <summary>
/// Daily group-level harvest transaction recorded in kilograms (KG).
/// </summary>
public class HarvestRecord
{
    public int HarvestId { get; set; }

    [Required, MaxLength(40)]
    public string TransactionRef { get; set; } = string.Empty;

    public int GroupId { get; set; }
    public AgriculturalGroup Group { get; set; } = null!;

    public int RecordedByUserId { get; set; }
    public User RecordedByUser { get; set; } = null!;

    public DateOnly HarvestDate { get; set; }
    public decimal TotalKg { get; set; }

    [MaxLength(500)]
    public string Notes { get; set; } = string.Empty;

    public bool DuplicateConfirmed { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ProcessingRecord> ProcessingRecords { get; set; } = new List<ProcessingRecord>();
}
