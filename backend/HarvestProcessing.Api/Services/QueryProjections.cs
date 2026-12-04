using HarvestProcessing.Api.Dtos;
using HarvestProcessing.Api.Models;

namespace HarvestProcessing.Api.Services;

/// <summary>
/// Shared projection helpers so harvest, processing, and group metrics are computed uniformly.
/// </summary>
public static class QueryProjections
{
    public static HarvestDto ToHarvestDto(HarvestRecord h)
    {
        var cleanKg = h.ProcessingRecords.Sum(p => p.CleanKg);
        var rejectedKg = h.ProcessingRecords.Sum(p => p.RejectedKg);
        var processedKg = cleanKg + rejectedKg;
        var remainingKg = Math.Max(0m, h.TotalKg - processedKg);
        var status = ProductionMetrics.GetHarvestStatus(h.TotalKg, processedKg);

        return new HarvestDto(
            h.HarvestId,
            h.TransactionRef,
            h.GroupId,
            h.Group.GroupCode,
            h.Group.GroupName,
            h.RecordedByUserId,
            h.RecordedByUser.FullName,
            h.HarvestDate,
            h.TotalKg,
            processedKg,
            cleanKg,
            rejectedKg,
            remainingKg,
            status,
            h.Notes,
            h.DuplicateConfirmed,
            h.CreatedAt);
    }

    public static ProcessingDto ToProcessingDto(ProcessingRecord p)
    {
        var processedKg = p.CleanKg + p.RejectedKg;
        return new ProcessingDto(
            p.ProcessingId,
            p.ProcessingRef,
            p.HarvestId,
            p.Harvest.TransactionRef,
            p.Harvest.GroupId,
            p.Harvest.Group.GroupCode,
            p.Harvest.Group.GroupName,
            p.Harvest.HarvestDate,
            p.Harvest.TotalKg,
            p.RecordedByUserId,
            p.RecordedByUser.FullName,
            p.ProcessingDate,
            p.CleanKg,
            p.RejectedKg,
            processedKg,
            ProductionMetrics.CalculatePercentage(p.CleanKg, processedKg),
            ProductionMetrics.CalculatePercentage(p.RejectedKg, processedKg),
            p.RejectionReason,
            p.IsDiscarded,
            p.DisposalDate,
            p.DisposalNotes,
            p.CreatedAt);
    }

    public static GroupProductionRowDto BuildGroupProductionRow(
        AgriculturalGroup group,
        IReadOnlyCollection<HarvestRecord> harvests,
        IReadOnlyCollection<ProcessingRecord> processings)
    {
        var totalHarvested = harvests.Sum(h => h.TotalKg);
        var totalClean = processings.Sum(p => p.CleanKg);
        var totalRejected = processings.Sum(p => p.RejectedKg);
        var totalProcessed = totalClean + totalRejected;
        var pendingKg = Math.Max(0m, totalHarvested - totalProcessed);

        return new GroupProductionRowDto(
            group.GroupId,
            group.GroupCode,
            group.GroupName,
            group.IsActive,
            harvests.Count,
            processings.Count,
            totalHarvested,
            totalProcessed,
            pendingKg,
            totalClean,
            totalRejected,
            ProductionMetrics.CalculatePercentage(totalClean, totalProcessed),
            ProductionMetrics.CalculatePercentage(totalRejected, totalProcessed));
    }
}
