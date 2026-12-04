using System.ComponentModel.DataAnnotations;

namespace HarvestProcessing.Api.Dtos;

public record HarvestDto(
    int HarvestId,
    string TransactionRef,
    int GroupId,
    string GroupCode,
    string GroupName,
    int RecordedByUserId,
    string RecordedByName,
    DateOnly HarvestDate,
    decimal TotalKg,
    decimal ProcessedKg,
    decimal CleanKg,
    decimal RejectedKg,
    decimal RemainingKg,
    string Status,
    string Notes,
    bool DuplicateConfirmed,
    DateTime CreatedAt);

public record CreateHarvestRequest(
    int GroupId,
    DateOnly HarvestDate,
    decimal TotalKg,
    [MaxLength(500)] string? Notes,
    bool DuplicateConfirmed = false);

public record UpdateHarvestRequest(
    int GroupId,
    DateOnly HarvestDate,
    decimal TotalKg,
    [MaxLength(500)] string? Notes);

public record DuplicateCheckResponse(
    bool HasDuplicate,
    int ExistingCount,
    IReadOnlyList<string> ExistingRefs);
