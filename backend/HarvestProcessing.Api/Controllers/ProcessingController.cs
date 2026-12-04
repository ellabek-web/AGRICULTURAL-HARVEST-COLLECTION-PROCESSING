using HarvestProcessing.Api.Data;
using HarvestProcessing.Api.Dtos;
using HarvestProcessing.Api.Models;
using HarvestProcessing.Api.Security;
using HarvestProcessing.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HarvestProcessing.Api.Controllers;

[ApiController]
[Route("api/processing")]
[Authorize]
public class ProcessingController(AppDbContext db, AuditService auditService) : ControllerBase
{
    [HttpGet]
    [RequirePermission(Permissions.ProcessingView)]
    public async Task<ActionResult<IReadOnlyList<ProcessingDto>>> GetAll(
        [FromQuery] int? groupId,
        [FromQuery] int? harvestId,
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate)
    {
        var query = BuildProcessingQuery(groupId, harvestId, fromDate, toDate);
        var items = await query
            .OrderByDescending(p => p.ProcessingDate)
            .ThenByDescending(p => p.ProcessingId)
            .ToListAsync();

        return Ok(items.Select(QueryProjections.ToProcessingDto).ToList());
    }

    [HttpGet("rejections")]
    [RequirePermission(Permissions.RejectionsView)]
    public async Task<ActionResult<IReadOnlyList<ProcessingDto>>> GetRejections(
        [FromQuery] int? groupId,
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate)
    {
        var query = BuildProcessingQuery(groupId, null, fromDate, toDate)
            .Where(p => p.RejectedKg > 0m);

        var items = await query
            .OrderByDescending(p => p.DisposalDate ?? p.ProcessingDate)
            .ThenByDescending(p => p.ProcessingId)
            .ToListAsync();

        return Ok(items.Select(QueryProjections.ToProcessingDto).ToList());
    }

    [HttpPost]
    [RequirePermission(Permissions.ProcessingCreate)]
    public async Task<ActionResult<ProcessingDto>> Create([FromBody] CreateProcessingRequest request)
    {
        var cleanKg = Math.Round(request.CleanKg, 2, MidpointRounding.AwayFromZero);
        var rejectedKg = Math.Round(request.RejectedKg, 2, MidpointRounding.AwayFromZero);

        // BR-05: Clean and rejected quantities must be non-negative and batch total > 0.
        if (cleanKg < 0m || rejectedKg < 0m)
        {
            return BadRequest(new { message = "Clean and rejected quantities cannot be negative (BR-05)." });
        }

        var batchTotal = cleanKg + rejectedKg;
        if (batchTotal <= 0m)
        {
            return BadRequest(new { message = "Processed batch quantity (Clean + Rejected) must be greater than 0 KG." });
        }

        // BR-04: Processing must reference an existing harvest record.
        var harvest = await db.HarvestRecords
            .Include(h => h.Group)
            .Include(h => h.ProcessingRecords)
            .FirstOrDefaultAsync(h => h.HarvestId == request.HarvestId);

        if (harvest is null)
        {
            return NotFound(new { message = "Referenced harvest record does not exist (BR-04)." });
        }

        // BR-06 + multi-batch control: Clean + Rejected must not exceed remaining unprocessed KG.
        var alreadyProcessed = harvest.ProcessingRecords.Sum(p => p.CleanKg + p.RejectedKg);
        var remainingKg = harvest.TotalKg - alreadyProcessed;

        if (remainingKg <= 0m)
        {
            return BadRequest(new { message = $"Harvest '{harvest.TransactionRef}' is already fully processed." });
        }

        if (batchTotal > remainingKg)
        {
            return BadRequest(new
            {
                message = $"Processed quantity ({batchTotal:F2} KG) exceeds remaining unprocessed quantity ({remainingKg:F2} KG) for {harvest.TransactionRef} (BR-06)."
            });
        }

        // BR-07 & BR-08: Rejected herbs require reason and are permanently marked discarded.
        if (rejectedKg > 0m && string.IsNullOrWhiteSpace(request.RejectionReason))
        {
            return BadRequest(new { message = "Rejection reason is required when rejected quantity is greater than 0 KG." });
        }

        var (userId, username) = AuditService.GetActor(User);
        var nextId = (await db.ProcessingRecords.MaxAsync(p => (int?)p.ProcessingId) ?? 0) + 1;
        var procRef = $"PRC-{request.ProcessingDate:yyyyMMdd}-{nextId:D4}";

        var record = new ProcessingRecord
        {
            ProcessingRef = procRef,
            HarvestId = harvest.HarvestId,
            RecordedByUserId = userId,
            ProcessingDate = request.ProcessingDate,
            CleanKg = cleanKg,
            RejectedKg = rejectedKg,
            RejectionReason = rejectedKg > 0m ? request.RejectionReason!.Trim() : null,
            IsDiscarded = rejectedKg > 0m,
            DisposalDate = rejectedKg > 0m ? (request.DisposalDate ?? request.ProcessingDate) : null,
            DisposalNotes = rejectedKg > 0m
                ? (string.IsNullOrWhiteSpace(request.DisposalNotes)
                    ? "Permanently discarded and excluded from usable inventory."
                    : request.DisposalNotes.Trim())
                : null,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        db.ProcessingRecords.Add(record);
        await db.SaveChangesAsync();

        var newRemaining = remainingKg - batchTotal;
        var newStatus = ProductionMetrics.GetHarvestStatus(harvest.TotalKg, alreadyProcessed + batchTotal);

        await auditService.LogAsync(userId, username, "CREATE_PROCESSING", "ProcessingRecord", record.ProcessingId.ToString(),
            $"Processed batch {record.ProcessingRef} for {harvest.TransactionRef} ({harvest.Group.GroupName}): Clean={cleanKg:F2} KG, Rejected={rejectedKg:F2} KG, IsDiscarded={record.IsDiscarded}, Remaining={newRemaining:F2} KG ({newStatus}).");

        var loaded = await db.ProcessingRecords
            .AsNoTracking()
            .Include(p => p.RecordedByUser)
            .Include(p => p.Harvest)
            .ThenInclude(h => h.Group)
            .FirstAsync(p => p.ProcessingId == record.ProcessingId);

        return CreatedAtAction(nameof(GetAll), new { harvestId = harvest.HarvestId }, QueryProjections.ToProcessingDto(loaded));
    }

    [HttpPut("{id:int}")]
    [RequirePermission(Permissions.ProcessingEdit)]
    public async Task<ActionResult<ProcessingDto>> Update(
        int id,
        [FromBody] UpdateProcessingRequest request)
    {
        var cleanKg = Math.Round(request.CleanKg, 2, MidpointRounding.AwayFromZero);
        var rejectedKg = Math.Round(request.RejectedKg, 2, MidpointRounding.AwayFromZero);

        if (cleanKg < 0m || rejectedKg < 0m)
        {
            return BadRequest(new { message = "Clean and rejected quantities cannot be negative (BR-05)." });
        }

        var batchTotal = cleanKg + rejectedKg;
        if (batchTotal <= 0m)
        {
            return BadRequest(new { message = "Processed batch quantity (Clean + Rejected) must be greater than 0 KG." });
        }

        var record = await db.ProcessingRecords
            .Include(p => p.Harvest)
            .ThenInclude(h => h.Group)
            .Include(p => p.Harvest)
            .ThenInclude(h => h.ProcessingRecords)
            .FirstOrDefaultAsync(p => p.ProcessingId == id);

        if (record is null)
        {
            return NotFound(new { message = "Processing record not found." });
        }

        var otherProcessed = record.Harvest.ProcessingRecords
            .Where(p => p.ProcessingId != record.ProcessingId)
            .Sum(p => p.CleanKg + p.RejectedKg);
        var availableForBatch = record.Harvest.TotalKg - otherProcessed;

        if (batchTotal > availableForBatch)
        {
            return BadRequest(new
            {
                message = $"Updated quantity ({batchTotal:F2} KG) exceeds the available quantity ({availableForBatch:F2} KG) after accounting for other batches (BR-06)."
            });
        }

        if (rejectedKg > 0m && string.IsNullOrWhiteSpace(request.RejectionReason))
        {
            return BadRequest(new { message = "Rejection reason is required when rejected quantity is greater than 0 KG." });
        }

        var previousValues =
            $"Date={record.ProcessingDate:yyyy-MM-dd}, Clean={record.CleanKg:F2}, Rejected={record.RejectedKg:F2}";

        record.ProcessingDate = request.ProcessingDate;
        record.CleanKg = cleanKg;
        record.RejectedKg = rejectedKg;
        record.RejectionReason = rejectedKg > 0m ? request.RejectionReason!.Trim() : null;
        record.IsDiscarded = rejectedKg > 0m;
        record.DisposalDate = rejectedKg > 0m
            ? (request.DisposalDate ?? request.ProcessingDate)
            : null;
        record.DisposalNotes = rejectedKg > 0m
            ? (string.IsNullOrWhiteSpace(request.DisposalNotes)
                ? "Permanently discarded and excluded from usable inventory."
                : request.DisposalNotes.Trim())
            : null;
        record.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();

        var (userId, username) = AuditService.GetActor(User);
        var totalProcessed = otherProcessed + batchTotal;
        var remainingKg = Math.Max(0m, record.Harvest.TotalKg - totalProcessed);
        var status = ProductionMetrics.GetHarvestStatus(record.Harvest.TotalKg, totalProcessed);

        await auditService.LogAsync(
            userId,
            username,
            "UPDATE_PROCESSING",
            "ProcessingRecord",
            record.ProcessingId.ToString(),
            $"Updated {record.ProcessingRef} for {record.Harvest.TransactionRef} ({record.Harvest.Group.GroupName}): {previousValues} -> Date={record.ProcessingDate:yyyy-MM-dd}, Clean={cleanKg:F2}, Rejected={rejectedKg:F2}, Remaining={remainingKg:F2} KG ({status}).");

        var loaded = await db.ProcessingRecords
            .AsNoTracking()
            .Include(p => p.RecordedByUser)
            .Include(p => p.Harvest)
            .ThenInclude(h => h.Group)
            .FirstAsync(p => p.ProcessingId == record.ProcessingId);

        return Ok(QueryProjections.ToProcessingDto(loaded));
    }

    private IQueryable<ProcessingRecord> BuildProcessingQuery(
        int? groupId,
        int? harvestId,
        DateOnly? fromDate,
        DateOnly? toDate)
    {
        var query = db.ProcessingRecords
            .AsNoTracking()
            .Include(p => p.RecordedByUser)
            .Include(p => p.Harvest)
            .ThenInclude(h => h.Group)
            .AsQueryable();

        if (groupId.HasValue)
        {
            query = query.Where(p => p.Harvest.GroupId == groupId.Value);
        }

        if (harvestId.HasValue)
        {
            query = query.Where(p => p.HarvestId == harvestId.Value);
        }

        if (fromDate.HasValue)
        {
            query = query.Where(p => p.ProcessingDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(p => p.ProcessingDate <= toDate.Value);
        }

        return query;
    }
}
