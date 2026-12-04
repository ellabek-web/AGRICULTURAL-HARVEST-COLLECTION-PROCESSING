namespace HarvestProcessing.Api.Dtos;

public record GroupProductionRowDto(
    int GroupId,
    string GroupCode,
    string GroupName,
    bool IsActive,
    int HarvestTransactions,
    int ProcessingBatches,
    decimal TotalHarvestedKg,
    decimal TotalProcessedKg,
    decimal PendingKg,
    decimal TotalCleanKg,
    decimal TotalRejectedKg,
    decimal CleaningEfficiencyPercent,
    decimal RejectionRatePercent);

public record DashboardSummaryDto(
    DateOnly ReferenceDate,
    decimal TodayHarvestedKg,
    decimal TodayCleanKg,
    decimal TodayRejectedKg,
    int PendingHarvestCount,
    decimal PendingProcessingKg,
    decimal PeriodTotalHarvestedKg,
    decimal PeriodTotalProcessedKg,
    decimal PeriodTotalCleanKg,
    decimal PeriodTotalRejectedKg,
    decimal PeriodCleaningEfficiencyPercent,
    decimal PeriodRejectionRatePercent,
    string? TopProducingGroupName,
    decimal TopProducingGroupCleanKg,
    IReadOnlyList<GroupProductionRowDto> GroupBreakdown,
    IReadOnlyList<HarvestDto> RecentHarvests,
    IReadOnlyList<ProcessingDto> RecentProcessing);

public record MonthlyProductionRowDto(
    int Year,
    int Month,
    string MonthLabel,
    int? GroupId,
    string GroupName,
    decimal TotalHarvestedKg,
    decimal TotalProcessedKg,
    decimal TotalCleanKg,
    decimal TotalRejectedKg,
    decimal CleaningEfficiencyPercent,
    decimal RejectionRatePercent);

public record AnnualProductionSummaryDto(
    int Year,
    decimal TotalHarvestedKg,
    decimal TotalProcessedKg,
    decimal TotalCleanKg,
    decimal TotalRejectedKg,
    decimal CleaningEfficiencyPercent,
    decimal RejectionRatePercent,
    IReadOnlyList<MonthlyProductionRowDto> MonthlyTotals,
    IReadOnlyList<GroupProductionRowDto> GroupTotals);
