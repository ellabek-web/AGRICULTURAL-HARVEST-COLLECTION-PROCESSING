using System.Globalization;
using System.Text;
using HarvestProcessing.Api.Data;
using HarvestProcessing.Api.Dtos;
using HarvestProcessing.Api.Security;
using HarvestProcessing.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HarvestProcessing.Api.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize]
public class ReportsController(AppDbContext db) : ControllerBase
{
    [HttpGet("dashboard")]
    [RequirePermission(Permissions.ReportsView)]
    public async Task<ActionResult<DashboardSummaryDto>> GetDashboard(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var start = fromDate ?? today.AddDays(-29);
        var end = toDate ?? today;
        if (start > end)
        {
            return BadRequest(new { message = "From date cannot be after to date." });
        }

        var groups = await db.Groups.AsNoTracking().OrderBy(g => g.GroupCode).ToListAsync();
        var allHarvests = await db.HarvestRecords
            .AsNoTracking()
            .Include(h => h.Group)
            .Include(h => h.RecordedByUser)
            .Include(h => h.ProcessingRecords)
            .ToListAsync();

        var allProcessings = await db.ProcessingRecords
            .AsNoTracking()
            .Include(p => p.RecordedByUser)
            .Include(p => p.Harvest)
            .ThenInclude(h => h.Group)
            .ToListAsync();

        var todayHarvested = allHarvests.Where(h => h.HarvestDate == today).Sum(h => h.TotalKg);
        var todayProc = allProcessings.Where(p => p.ProcessingDate == today).ToList();
        var todayClean = todayProc.Sum(p => p.CleanKg);
        var todayRejected = todayProc.Sum(p => p.RejectedKg);

        var pendingDtos = allHarvests.Select(QueryProjections.ToHarvestDto).Where(d => d.RemainingKg > 0m).ToList();
        var periodHarvests = allHarvests.Where(h => h.HarvestDate >= start && h.HarvestDate <= end).ToList();
        var periodProcessings = allProcessings.Where(p => p.ProcessingDate >= start && p.ProcessingDate <= end).ToList();

        var periodHarvestedKg = periodHarvests.Sum(h => h.TotalKg);
        var periodCleanKg = periodProcessings.Sum(p => p.CleanKg);
        var periodRejectedKg = periodProcessings.Sum(p => p.RejectedKg);
        var periodProcessedKg = periodCleanKg + periodRejectedKg;

        var groupBreakdown = groups.Select(g => QueryProjections.BuildGroupProductionRow(
            g,
            periodHarvests.Where(h => h.GroupId == g.GroupId).ToList(),
            periodProcessings.Where(p => p.Harvest.GroupId == g.GroupId).ToList())).ToList();

        var topGroup = groupBreakdown.OrderByDescending(g => g.TotalCleanKg).FirstOrDefault();

        var recentHarvests = allHarvests
            .OrderByDescending(h => h.HarvestDate)
            .ThenByDescending(h => h.HarvestId)
            .Take(5)
            .Select(QueryProjections.ToHarvestDto)
            .ToList();

        var recentProcessing = allProcessings
            .OrderByDescending(p => p.ProcessingDate)
            .ThenByDescending(p => p.ProcessingId)
            .Take(5)
            .Select(QueryProjections.ToProcessingDto)
            .ToList();

        return Ok(new DashboardSummaryDto(
            today,
            todayHarvested,
            todayClean,
            todayRejected,
            pendingDtos.Count,
            pendingDtos.Sum(d => d.RemainingKg),
            periodHarvestedKg,
            periodProcessedKg,
            periodCleanKg,
            periodRejectedKg,
            ProductionMetrics.CalculatePercentage(periodCleanKg, periodProcessedKg),
            ProductionMetrics.CalculatePercentage(periodRejectedKg, periodProcessedKg),
            topGroup?.TotalCleanKg > 0 ? topGroup.GroupName : null,
            topGroup?.TotalCleanKg ?? 0m,
            groupBreakdown,
            recentHarvests,
            recentProcessing));
    }

    [HttpGet("comparison")]
    [RequirePermission(Permissions.ReportsView)]
    public async Task<ActionResult<IReadOnlyList<GroupProductionRowDto>>> GetGroupComparison(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate)
    {
        var groups = await db.Groups.AsNoTracking().OrderBy(g => g.GroupCode).ToListAsync();

        var harvestQuery = db.HarvestRecords.AsNoTracking().AsQueryable();
        var procQuery = db.ProcessingRecords.AsNoTracking().Include(p => p.Harvest).AsQueryable();

        if (fromDate.HasValue)
        {
            harvestQuery = harvestQuery.Where(h => h.HarvestDate >= fromDate.Value);
            procQuery = procQuery.Where(p => p.ProcessingDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            harvestQuery = harvestQuery.Where(h => h.HarvestDate <= toDate.Value);
            procQuery = procQuery.Where(p => p.ProcessingDate <= toDate.Value);
        }

        var harvests = await harvestQuery.ToListAsync();
        var processings = await procQuery.ToListAsync();

        var rows = groups
            .Select(g => QueryProjections.BuildGroupProductionRow(
                g,
                harvests.Where(h => h.GroupId == g.GroupId).ToList(),
                processings.Where(p => p.Harvest.GroupId == g.GroupId).ToList()))
            .OrderByDescending(r => r.TotalCleanKg)
            .ThenBy(r => r.GroupCode)
            .ToList();

        return Ok(rows);
    }

    [HttpGet("monthly")]
    [RequirePermission(Permissions.ReportsView)]
    public async Task<ActionResult<IReadOnlyList<MonthlyProductionRowDto>>> GetMonthly(
        [FromQuery] int? year,
        [FromQuery] int? groupId)
    {
        var targetYear = year ?? DateTime.UtcNow.Year;
        var start = new DateOnly(targetYear, 1, 1);
        var end = new DateOnly(targetYear, 12, 31);

        var harvestQuery = db.HarvestRecords.AsNoTracking()
            .Where(h => h.HarvestDate >= start && h.HarvestDate <= end);
        var procQuery = db.ProcessingRecords.AsNoTracking()
            .Include(p => p.Harvest)
            .Where(p => p.ProcessingDate >= start && p.ProcessingDate <= end);

        string groupLabel = "All Groups";
        if (groupId.HasValue)
        {
            var grp = await db.Groups.AsNoTracking().FirstOrDefaultAsync(g => g.GroupId == groupId.Value);
            if (grp is null)
            {
                return NotFound(new { message = "Group not found." });
            }
            groupLabel = grp.GroupName;
            harvestQuery = harvestQuery.Where(h => h.GroupId == groupId.Value);
            procQuery = procQuery.Where(p => p.Harvest.GroupId == groupId.Value);
        }

        var harvests = await harvestQuery.ToListAsync();
        var processings = await procQuery.ToListAsync();

        var rows = Enumerable.Range(1, 12).Select(month =>
        {
            var mHarvested = harvests.Where(h => h.HarvestDate.Month == month).Sum(h => h.TotalKg);
            var mProc = processings.Where(p => p.ProcessingDate.Month == month).ToList();
            var mClean = mProc.Sum(p => p.CleanKg);
            var mRejected = mProc.Sum(p => p.RejectedKg);
            var mProcessed = mClean + mRejected;

            return new MonthlyProductionRowDto(
                targetYear,
                month,
                CultureInfo.InvariantCulture.DateTimeFormat.GetAbbreviatedMonthName(month),
                groupId,
                groupLabel,
                mHarvested,
                mProcessed,
                mClean,
                mRejected,
                ProductionMetrics.CalculatePercentage(mClean, mProcessed),
                ProductionMetrics.CalculatePercentage(mRejected, mProcessed));
        }).ToList();

        return Ok(rows);
    }

    [HttpGet("annual")]
    [RequirePermission(Permissions.ReportsView)]
    public async Task<ActionResult<AnnualProductionSummaryDto>> GetAnnual([FromQuery] int? year)
    {
        var targetYear = year ?? DateTime.UtcNow.Year;
        var start = new DateOnly(targetYear, 1, 1);
        var end = new DateOnly(targetYear, 12, 31);

        var groups = await db.Groups.AsNoTracking().OrderBy(g => g.GroupCode).ToListAsync();
        var harvests = await db.HarvestRecords.AsNoTracking()
            .Where(h => h.HarvestDate >= start && h.HarvestDate <= end)
            .ToListAsync();
        var processings = await db.ProcessingRecords.AsNoTracking()
            .Include(p => p.Harvest)
            .Where(p => p.ProcessingDate >= start && p.ProcessingDate <= end)
            .ToListAsync();

        var monthlyRows = Enumerable.Range(1, 12).Select(month =>
        {
            var mHarvested = harvests.Where(h => h.HarvestDate.Month == month).Sum(h => h.TotalKg);
            var mProc = processings.Where(p => p.ProcessingDate.Month == month).ToList();
            var mClean = mProc.Sum(p => p.CleanKg);
            var mRejected = mProc.Sum(p => p.RejectedKg);
            var mProcessed = mClean + mRejected;

            return new MonthlyProductionRowDto(
                targetYear,
                month,
                CultureInfo.InvariantCulture.DateTimeFormat.GetAbbreviatedMonthName(month),
                null,
                "All Groups",
                mHarvested,
                mProcessed,
                mClean,
                mRejected,
                ProductionMetrics.CalculatePercentage(mClean, mProcessed),
                ProductionMetrics.CalculatePercentage(mRejected, mProcessed));
        }).ToList();

        var groupRows = groups.Select(g => QueryProjections.BuildGroupProductionRow(
            g,
            harvests.Where(h => h.GroupId == g.GroupId).ToList(),
            processings.Where(p => p.Harvest.GroupId == g.GroupId).ToList())).ToList();

        var totalHarvested = harvests.Sum(h => h.TotalKg);
        var totalClean = processings.Sum(p => p.CleanKg);
        var totalRejected = processings.Sum(p => p.RejectedKg);
        var totalProcessed = totalClean + totalRejected;

        return Ok(new AnnualProductionSummaryDto(
            targetYear,
            totalHarvested,
            totalProcessed,
            totalClean,
            totalRejected,
            ProductionMetrics.CalculatePercentage(totalClean, totalProcessed),
            ProductionMetrics.CalculatePercentage(totalRejected, totalProcessed),
            monthlyRows,
            groupRows));
    }

    [HttpGet("export")]
    [RequirePermission(Permissions.ReportsExport)]
    public async Task<IActionResult> ExportCsv(
        [FromQuery] string type = "comparison",
        [FromQuery] int? groupId = null,
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null,
        [FromQuery] int? year = null)
    {
        var sb = new StringBuilder();
        var fileName = $"harvest-report-{type}-{(year?.ToString() ?? DateTime.UtcNow.ToString("yyyyMMdd"))}.csv";

        switch (type.ToLowerInvariant())
        {
            case "harvest":
            {
                sb.AppendLine("TransactionRef,HarvestDate,GroupCode,GroupName,TotalKG,ProcessedKG,CleanKG,RejectedKG,RemainingKG,Status,RecordedBy");
                var q = db.HarvestRecords.AsNoTracking()
                    .Include(h => h.Group).Include(h => h.RecordedByUser).Include(h => h.ProcessingRecords).AsQueryable();
                if (groupId.HasValue) q = q.Where(h => h.GroupId == groupId.Value);
                if (fromDate.HasValue) q = q.Where(h => h.HarvestDate >= fromDate.Value);
                if (toDate.HasValue) q = q.Where(h => h.HarvestDate <= toDate.Value);
                var rows = (await q.OrderByDescending(h => h.HarvestDate).ToListAsync()).Select(QueryProjections.ToHarvestDto);
                foreach (var r in rows)
                {
                    sb.AppendLine($"{Csv(r.TransactionRef)},{r.HarvestDate:yyyy-MM-dd},{Csv(r.GroupCode)},{Csv(r.GroupName)},{r.TotalKg:F2},{r.ProcessedKg:F2},{r.CleanKg:F2},{r.RejectedKg:F2},{r.RemainingKg:F2},{Csv(r.Status)},{Csv(r.RecordedByName)}");
                }
                break;
            }
            case "processing":
            case "rejections":
            {
                sb.AppendLine("ProcessingRef,ProcessingDate,HarvestRef,GroupName,CleanKG,RejectedKG,ProcessedKG,CleaningEfficiencyPct,RejectionRatePct,IsDiscarded,RejectionReason,DisposalDate,RecordedBy");
                var q = db.ProcessingRecords.AsNoTracking()
                    .Include(p => p.RecordedByUser).Include(p => p.Harvest).ThenInclude(h => h.Group).AsQueryable();
                if (type.Equals("rejections", StringComparison.OrdinalIgnoreCase)) q = q.Where(p => p.RejectedKg > 0m);
                if (groupId.HasValue) q = q.Where(p => p.Harvest.GroupId == groupId.Value);
                if (fromDate.HasValue) q = q.Where(p => p.ProcessingDate >= fromDate.Value);
                if (toDate.HasValue) q = q.Where(p => p.ProcessingDate <= toDate.Value);
                var rows = (await q.OrderByDescending(p => p.ProcessingDate).ToListAsync()).Select(QueryProjections.ToProcessingDto);
                foreach (var r in rows)
                {
                    sb.AppendLine($"{Csv(r.ProcessingRef)},{r.ProcessingDate:yyyy-MM-dd},{Csv(r.HarvestTransactionRef)},{Csv(r.GroupName)},{r.CleanKg:F2},{r.RejectedKg:F2},{r.ProcessedKg:F2},{r.CleaningEfficiencyPercent:F2},{r.RejectionRatePercent:F2},{r.IsDiscarded},{Csv(r.RejectionReason ?? "")},{r.DisposalDate?.ToString("yyyy-MM-dd") ?? ""},{Csv(r.RecordedByName)}");
                }
                break;
            }
            case "monthly":
            {
                var targetYear = year ?? DateTime.UtcNow.Year;
                if (targetYear is < 1 or > 9999)
                {
                    return BadRequest(new { message = "Year must be between 1 and 9999." });
                }

                var start = new DateOnly(targetYear, 1, 1);
                var end = new DateOnly(targetYear, 12, 31);
                var harvestQuery = db.HarvestRecords.AsNoTracking()
                    .Where(h => h.HarvestDate >= start && h.HarvestDate <= end);
                var processingQuery = db.ProcessingRecords.AsNoTracking()
                    .Include(p => p.Harvest)
                    .Where(p => p.ProcessingDate >= start && p.ProcessingDate <= end);

                var scope = "All Groups";
                if (groupId.HasValue)
                {
                    var group = await db.Groups.AsNoTracking()
                        .FirstOrDefaultAsync(g => g.GroupId == groupId.Value);
                    if (group is null)
                    {
                        return NotFound(new { message = "Group not found." });
                    }

                    scope = group.GroupName;
                    harvestQuery = harvestQuery.Where(h => h.GroupId == groupId.Value);
                    processingQuery = processingQuery.Where(p => p.Harvest.GroupId == groupId.Value);
                }

                var harvests = await harvestQuery.ToListAsync();
                var processings = await processingQuery.ToListAsync();
                sb.AppendLine("Year,Month,Scope,TotalHarvestedKG,TotalProcessedKG,TotalCleanKG,TotalRejectedKG,CleaningEfficiencyPct,RejectionRatePct");
                foreach (var month in Enumerable.Range(1, 12))
                {
                    var harvested = harvests.Where(h => h.HarvestDate.Month == month).Sum(h => h.TotalKg);
                    var monthProcessings = processings.Where(p => p.ProcessingDate.Month == month).ToList();
                    var clean = monthProcessings.Sum(p => p.CleanKg);
                    var rejected = monthProcessings.Sum(p => p.RejectedKg);
                    var processed = clean + rejected;
                    sb.AppendLine($"{targetYear},{Csv(CultureInfo.InvariantCulture.DateTimeFormat.GetAbbreviatedMonthName(month))},{Csv(scope)},{harvested:F2},{processed:F2},{clean:F2},{rejected:F2},{ProductionMetrics.CalculatePercentage(clean, processed):F2},{ProductionMetrics.CalculatePercentage(rejected, processed):F2}");
                }
                break;
            }
            case "annual":
            {
                var targetYear = year ?? DateTime.UtcNow.Year;
                if (targetYear is < 1 or > 9999)
                {
                    return BadRequest(new { message = "Year must be between 1 and 9999." });
                }

                var start = new DateOnly(targetYear, 1, 1);
                var end = new DateOnly(targetYear, 12, 31);
                var groups = await db.Groups.AsNoTracking().OrderBy(g => g.GroupCode).ToListAsync();
                var harvests = await db.HarvestRecords.AsNoTracking()
                    .Where(h => h.HarvestDate >= start && h.HarvestDate <= end)
                    .ToListAsync();
                var processings = await db.ProcessingRecords.AsNoTracking()
                    .Include(p => p.Harvest)
                    .Where(p => p.ProcessingDate >= start && p.ProcessingDate <= end)
                    .ToListAsync();

                sb.AppendLine("Section,Label,TotalHarvestedKG,TotalProcessedKG,TotalCleanKG,TotalRejectedKG,CleaningEfficiencyPct,RejectionRatePct");
                var totalHarvested = harvests.Sum(h => h.TotalKg);
                var totalClean = processings.Sum(p => p.CleanKg);
                var totalRejected = processings.Sum(p => p.RejectedKg);
                var totalProcessed = totalClean + totalRejected;
                sb.AppendLine($"Summary,{targetYear},{totalHarvested:F2},{totalProcessed:F2},{totalClean:F2},{totalRejected:F2},{ProductionMetrics.CalculatePercentage(totalClean, totalProcessed):F2},{ProductionMetrics.CalculatePercentage(totalRejected, totalProcessed):F2}");

                foreach (var month in Enumerable.Range(1, 12))
                {
                    var harvested = harvests.Where(h => h.HarvestDate.Month == month).Sum(h => h.TotalKg);
                    var monthProcessings = processings.Where(p => p.ProcessingDate.Month == month).ToList();
                    var clean = monthProcessings.Sum(p => p.CleanKg);
                    var rejected = monthProcessings.Sum(p => p.RejectedKg);
                    var processed = clean + rejected;
                    sb.AppendLine($"Month,{Csv(CultureInfo.InvariantCulture.DateTimeFormat.GetAbbreviatedMonthName(month))},{harvested:F2},{processed:F2},{clean:F2},{rejected:F2},{ProductionMetrics.CalculatePercentage(clean, processed):F2},{ProductionMetrics.CalculatePercentage(rejected, processed):F2}");
                }

                foreach (var group in groups)
                {
                    var row = QueryProjections.BuildGroupProductionRow(
                        group,
                        harvests.Where(h => h.GroupId == group.GroupId).ToList(),
                        processings.Where(p => p.Harvest.GroupId == group.GroupId).ToList());
                    sb.AppendLine($"Group,{Csv($"{row.GroupCode} - {row.GroupName}")},{row.TotalHarvestedKg:F2},{row.TotalProcessedKg:F2},{row.TotalCleanKg:F2},{row.TotalRejectedKg:F2},{row.CleaningEfficiencyPercent:F2},{row.RejectionRatePercent:F2}");
                }
                break;
            }
            default:
            {
                sb.AppendLine("GroupCode,GroupName,HarvestTransactions,ProcessingBatches,TotalHarvestedKG,TotalProcessedKG,PendingKG,TotalCleanKG,TotalRejectedKG,CleaningEfficiencyPct,RejectionRatePct");
                var groups = await db.Groups.AsNoTracking().OrderBy(g => g.GroupCode).ToListAsync();
                var hq = db.HarvestRecords.AsNoTracking().AsQueryable();
                var pq = db.ProcessingRecords.AsNoTracking().Include(p => p.Harvest).AsQueryable();
                if (fromDate.HasValue)
                {
                    hq = hq.Where(h => h.HarvestDate >= fromDate.Value);
                    pq = pq.Where(p => p.ProcessingDate >= fromDate.Value);
                }
                if (toDate.HasValue)
                {
                    hq = hq.Where(h => h.HarvestDate <= toDate.Value);
                    pq = pq.Where(p => p.ProcessingDate <= toDate.Value);
                }
                var harvests = await hq.ToListAsync();
                var processings = await pq.ToListAsync();
                foreach (var g in groups)
                {
                    var r = QueryProjections.BuildGroupProductionRow(g, harvests.Where(h => h.GroupId == g.GroupId).ToList(), processings.Where(p => p.Harvest.GroupId == g.GroupId).ToList());
                    sb.AppendLine($"{Csv(r.GroupCode)},{Csv(r.GroupName)},{r.HarvestTransactions},{r.ProcessingBatches},{r.TotalHarvestedKg:F2},{r.TotalProcessedKg:F2},{r.PendingKg:F2},{r.TotalCleanKg:F2},{r.TotalRejectedKg:F2},{r.CleaningEfficiencyPercent:F2},{r.RejectionRatePercent:F2}");
                }
                break;
            }
        }

        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", fileName);
    }

    private static string Csv(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }
        return value;
    }
}
