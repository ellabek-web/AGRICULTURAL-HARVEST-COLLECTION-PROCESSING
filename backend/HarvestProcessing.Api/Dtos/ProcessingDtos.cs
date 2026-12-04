using System.ComponentModel.DataAnnotations;

namespace HarvestProcessing.Api.Dtos;

public record ProcessingDto(
    int ProcessingId,
    string ProcessingRef,
    int HarvestId,
    string HarvestTransactionRef,
    int GroupId,
    string GroupCode,
    string GroupName,
    DateOnly HarvestDate,
    decimal HarvestTotalKg,
    int RecordedByUserId,
    string RecordedByName,
    DateOnly ProcessingDate,
    decimal CleanKg,
    decimal RejectedKg,
    decimal ProcessedKg,
    decimal CleaningEfficiencyPercent,
    decimal RejectionRatePercent,
    string? RejectionReason,
    bool IsDiscarded,
    DateOnly? DisposalDate,
    string? DisposalNotes,
    DateTime CreatedAt);

public record CreateProcessingRequest(
    int HarvestId,
    DateOnly ProcessingDate,
    decimal CleanKg,
    decimal RejectedKg,
    [MaxLength(300)] string? RejectionReason,
    DateOnly? DisposalDate,
    [MaxLength(500)] string? DisposalNotes);

public record UpdateProcessingRequest(
    DateOnly ProcessingDate,
    decimal CleanKg,
    decimal RejectedKg,
    [MaxLength(300)] string? RejectionReason,
    DateOnly? DisposalDate,
    [MaxLength(500)] string? DisposalNotes);
