using System.ComponentModel.DataAnnotations;

namespace HarvestProcessing.Api.Dtos;

public record GroupSummaryDto(
    int GroupId,
    string GroupCode,
    string GroupName,
    string Description,
    bool IsActive,
    int MemberCount,
    int ActiveMemberCount,
    decimal TotalHarvestedKg,
    decimal TotalCleanKg,
    decimal TotalRejectedKg,
    decimal CleaningEfficiencyPercent,
    string? GroupLeaderName,
    string? GroupLeaderPhone);

public record MemberDto(
    int MemberId,
    int GroupId,
    string FullName,
    string MemberCode,
    string Phone,
    bool IsActive,
    DateTime CreatedAt,
    string Email,
    string Address,
    string IdentificationNumber,
    DateOnly? JoinedDate,
    string Notes,
    bool IsGroupLeader);

public record GroupDetailDto(
    int GroupId,
    string GroupCode,
    string GroupName,
    string Description,
    bool IsActive,
    DateTime CreatedAt,
    decimal TotalHarvestedKg,
    decimal TotalProcessedKg,
    decimal TotalCleanKg,
    decimal TotalRejectedKg,
    decimal CleaningEfficiencyPercent,
    decimal RejectionRatePercent,
    IReadOnlyList<MemberDto> Members);

public record SaveGroupRequest(
    [Required, MaxLength(20)] string GroupCode,
    [Required, MaxLength(120)] string GroupName,
    [MaxLength(500)] string Description);

public record UpdateStatusRequest(bool IsActive);

public record SaveMemberRequest(
    [Required, MaxLength(150)] string FullName,
    [MaxLength(30)] string? MemberCode = null,
    [MaxLength(30)] string? Phone = null,
    bool IsActive = true,
    [MaxLength(150)] string? Email = null,
    [MaxLength(250)] string? Address = null,
    [MaxLength(50)] string? IdentificationNumber = null,
    DateOnly? JoinedDate = null,
    [MaxLength(500)] string? Notes = null,
    bool IsGroupLeader = false);
