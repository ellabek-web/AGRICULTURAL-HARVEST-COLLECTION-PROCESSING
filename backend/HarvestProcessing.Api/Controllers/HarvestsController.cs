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
[Route("api/harvests")]
[Authorize]
public class HarvestsController(AppDbContext db, AuditService auditService) : ControllerBase
{
    [HttpGet]
    [RequirePermission(Permissions.HarvestView)]
    public async Task<ActionResult<IReadOnlyList<HarvestDto>>> GetAll(
        [FromQuery] int? groupId,
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        [FromQuery] string? status)
    {
        var query = db.HarvestRecords
            .AsNoTracking()
            .Include(h => h.Group)
            .Include(h => h.RecordedByUser)
            .Include(h => h.ProcessingRecords)
            .AsQueryable();

        if (groupId.HasValue)
        {
            query = query.Where(h => h.GroupId == groupId.Value);
        }

        if (fromDate.HasValue)
        {
            query = query.Where(h => h.HarvestDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(h => h.HarvestDate <= toDate.Value);
        }

        var records = await query
            .OrderByDescending(h => h.HarvestDate)
            .ThenByDescending(h => h.HarvestId)
            .ToListAsync();

        var dtos = records.Select(QueryProjections.ToHarvestDto);
        if (!string.IsNullOrWhiteSpace(status))
        {
            dtos = dtos.Where(d => string.Equals(d.Status, status, StringComparison.OrdinalIgnoreCase));
        }

        return Ok(dtos.ToList());
    }

    [HttpGet("pending")]
    [RequirePermission(Permissions.ProcessingView)]
    public async Task<ActionResult<IReadOnlyList<HarvestDto>>> GetPending([FromQuery] int? groupId)
    {
        var query = db.HarvestRecords
            .AsNoTracking()
            .Include(h => h.Group)
            .Include(h => h.RecordedByUser)
            .Include(h => h.ProcessingRecords)
            .AsQueryable();

        if (groupId.HasValue)
        {
            query = query.Where(h => h.GroupId == groupId.Value);
        }

        var records = await query
            .OrderBy(h => h.HarvestDate)
            .ThenBy(h => h.HarvestId)
            .ToListAsync();

        var pending = records
            .Select(QueryProjections.ToHarvestDto)
            .Where(d => d.RemainingKg > 0m)
            .ToList();

        return Ok(pending);
    }

    [HttpGet("check-duplicate")]
    [RequirePermission(Permissions.HarvestView)]
    public async Task<ActionResult<DuplicateCheckResponse>> CheckDuplicate(
        [FromQuery] int groupId,
        [FromQuery] DateOnly harvestDate)
    {
        var existing = await db.HarvestRecords
            .AsNoTracking()
            .Where(h => h.GroupId == groupId && h.HarvestDate == harvestDate)
            .Select(h => h.TransactionRef)
            .ToListAsync();

        return Ok(new DuplicateCheckResponse(
            existing.Count > 0,
            existing.Count,
            existing));
    }

    [HttpGet("{id:int}")]
    [RequirePermission(Permissions.HarvestView)]
    public async Task<ActionResult<HarvestDto>> GetById(int id)
    {
        var record = await db.HarvestRecords
            .AsNoTracking()
            .Include(h => h.Group)
            .Include(h => h.RecordedByUser)
            .Include(h => h.ProcessingRecords)
            .FirstOrDefaultAsync(h => h.HarvestId == id);

        if (record is null)
        {
            return NotFound(new { message = "Harvest record not found." });
        }

        return Ok(QueryProjections.ToHarvestDto(record));
    }

    [HttpPost]
    [RequirePermission(Permissions.HarvestCreate)]
    public async Task<ActionResult<HarvestDto>> Create([FromBody] CreateHarvestRequest request)
    {
        // BR-02: Harvest quantities must be greater than zero.
        if (request.TotalKg <= 0m)
        {
            return BadRequest(new { message = "Harvest quantity must be greater than 0 KG (BR-02)." });
        }

        // BR-01: Must belong to an existing active agricultural group.
        var group = await db.Groups.FirstOrDefaultAsync(g => g.GroupId == request.GroupId);
        if (group is null)
        {
            return BadRequest(new { message = "Selected agricultural group does not exist (BR-01)." });
        }

        if (!group.IsActive)
        {
            return BadRequest(new { message = "Cannot register harvest for an inactive agricultural group." });
        }

        // Duplicate-entry warning control (allows multiple harvests per group/date after explicit confirmation).
        var existingSameDay = await db.HarvestRecords
            .AsNoTracking()
            .Where(h => h.GroupId == request.GroupId && h.HarvestDate == request.HarvestDate)
            .Select(h => h.TransactionRef)
            .ToListAsync();

        if (existingSameDay.Count > 0 && !request.DuplicateConfirmed)
        {
            return Conflict(new
            {
                code = "DUPLICATE_HARVEST_WARNING",
                message = $"Group '{group.GroupName}' already has {existingSameDay.Count} harvest record(s) on {request.HarvestDate:yyyy-MM-dd}. Confirm to record an additional batch.",
                existingCount = existingSameDay.Count,
                existingRefs = existingSameDay
            });
        }

        // BR-03 & BR-10: Identify registrar and date.
        var (userId, username) = AuditService.GetActor(User);
        var nextId = (await db.HarvestRecords.MaxAsync(h => (int?)h.HarvestId) ?? 0) + 1;
        var txRef = $"HRV-{request.HarvestDate:yyyyMMdd}-{nextId:D4}";

        var record = new HarvestRecord
        {
            TransactionRef = txRef,
            GroupId = request.GroupId,
            RecordedByUserId = userId,
            HarvestDate = request.HarvestDate,
            TotalKg = Math.Round(request.TotalKg, 2, MidpointRounding.AwayFromZero),
            Notes = request.Notes?.Trim() ?? string.Empty,
            DuplicateConfirmed = existingSameDay.Count > 0 && request.DuplicateConfirmed,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        db.HarvestRecords.Add(record);
        await db.SaveChangesAsync();

        await auditService.LogAsync(userId, username, "CREATE_HARVEST", "HarvestRecord", record.HarvestId.ToString(),
            $"Registered {record.TotalKg:F2} KG for {group.GroupName} on {record.HarvestDate:yyyy-MM-dd} (Ref: {record.TransactionRef}, DuplicateConfirmed={record.DuplicateConfirmed}).");

        var loaded = await db.HarvestRecords
            .AsNoTracking()
            .Include(h => h.Group)
            .Include(h => h.RecordedByUser)
            .Include(h => h.ProcessingRecords)
            .FirstAsync(h => h.HarvestId == record.HarvestId);

        return CreatedAtAction(nameof(GetById), new { id = record.HarvestId }, QueryProjections.ToHarvestDto(loaded));
    }

    [HttpPut("{id:int}")]
    [RequirePermission(Permissions.HarvestEdit)]
    public async Task<ActionResult<HarvestDto>> Update(int id, [FromBody] UpdateHarvestRequest request)
    {
        if (request.TotalKg <= 0m)
        {
            return BadRequest(new { message = "Harvest quantity must be greater than 0 KG (BR-02)." });
        }

        var record = await db.HarvestRecords
            .Include(h => h.Group)
            .Include(h => h.RecordedByUser)
            .Include(h => h.ProcessingRecords)
            .FirstOrDefaultAsync(h => h.HarvestId == id);

        if (record is null)
        {
            return NotFound(new { message = "Harvest record not found." });
        }

        var group = await db.Groups.FirstOrDefaultAsync(g => g.GroupId == request.GroupId);
        if (group is null || !group.IsActive)
        {
            return BadRequest(new { message = "Target agricultural group is invalid or inactive." });
        }

        var alreadyProcessed = record.ProcessingRecords.Sum(p => p.CleanKg + p.RejectedKg);
        var roundedTotal = Math.Round(request.TotalKg, 2, MidpointRounding.AwayFromZero);
        if (roundedTotal < alreadyProcessed)
        {
            return BadRequest(new
            {
                message = $"Total KG ({roundedTotal:F2}) cannot be less than already processed KG ({alreadyProcessed:F2})."
            });
        }

        var oldTotal = record.TotalKg;
        record.GroupId = request.GroupId;
        record.HarvestDate = request.HarvestDate;
        record.TotalKg = roundedTotal;
        record.Notes = request.Notes?.Trim() ?? string.Empty;
        record.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();

        var (userId, username) = AuditService.GetActor(User);
        await auditService.LogAsync(userId, username, "UPDATE_HARVEST", "HarvestRecord", record.HarvestId.ToString(),
            $"Updated harvest {record.TransactionRef}: TotalKg {oldTotal:F2} -> {record.TotalKg:F2}.");

        var reloaded = await db.HarvestRecords
            .AsNoTracking()
            .Include(h => h.Group)
            .Include(h => h.RecordedByUser)
            .Include(h => h.ProcessingRecords)
            .FirstAsync(h => h.HarvestId == id);

        return Ok(QueryProjections.ToHarvestDto(reloaded));
    }
}
