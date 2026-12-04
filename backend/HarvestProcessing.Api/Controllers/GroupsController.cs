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
[Route("api/groups")]
[Authorize]
public class GroupsController(AppDbContext db, AuditService auditService) : ControllerBase
{
    [HttpGet]
    [RequirePermission(Permissions.GroupsView)]
    public async Task<ActionResult<IReadOnlyList<GroupSummaryDto>>> GetAll([FromQuery] bool? activeOnly)
    {
        var query = db.Groups
            .AsNoTracking()
            .Include(g => g.Members)
            .Include(g => g.HarvestRecords)
            .ThenInclude(h => h.ProcessingRecords)
            .AsQueryable();

        if (activeOnly == true)
        {
            query = query.Where(g => g.IsActive);
        }

        var groups = await query.OrderBy(g => g.GroupCode).ToListAsync();

        var result = groups.Select(g =>
        {
            var processings = g.HarvestRecords.SelectMany(h => h.ProcessingRecords).ToList();
            var totalHarvested = g.HarvestRecords.Sum(h => h.TotalKg);
            var totalClean = processings.Sum(p => p.CleanKg);
            var totalRejected = processings.Sum(p => p.RejectedKg);
            var totalProcessed = totalClean + totalRejected;

            return new GroupSummaryDto(
                g.GroupId,
                g.GroupCode,
                g.GroupName,
                g.Description,
                g.IsActive,
                g.Members.Count,
                g.Members.Count(m => m.IsActive),
                totalHarvested,
                totalClean,
                totalRejected,
                ProductionMetrics.CalculatePercentage(totalClean, totalProcessed));
        }).ToList();

        return Ok(result);
    }

    [HttpGet("{id:int}")]
    [RequirePermission(Permissions.GroupsView)]
    public async Task<ActionResult<GroupDetailDto>> GetById(int id)
    {
        var group = await db.Groups
            .AsNoTracking()
            .Include(g => g.Members.OrderBy(m => m.FullName))
            .Include(g => g.HarvestRecords)
            .ThenInclude(h => h.ProcessingRecords)
            .FirstOrDefaultAsync(g => g.GroupId == id);

        if (group is null)
        {
            return NotFound(new { message = "Agricultural group not found." });
        }

        var processings = group.HarvestRecords.SelectMany(h => h.ProcessingRecords).ToList();
        var totalHarvested = group.HarvestRecords.Sum(h => h.TotalKg);
        var totalClean = processings.Sum(p => p.CleanKg);
        var totalRejected = processings.Sum(p => p.RejectedKg);
        var totalProcessed = totalClean + totalRejected;

        var members = group.Members.Select(m => new MemberDto(
            m.MemberId,
            m.GroupId,
            m.FullName,
            m.MemberCode,
            m.Phone,
            m.IsActive,
            m.CreatedAt)).ToList();

        return Ok(new GroupDetailDto(
            group.GroupId,
            group.GroupCode,
            group.GroupName,
            group.Description,
            group.IsActive,
            group.CreatedAt,
            totalHarvested,
            totalProcessed,
            totalClean,
            totalRejected,
            ProductionMetrics.CalculatePercentage(totalClean, totalProcessed),
            ProductionMetrics.CalculatePercentage(totalRejected, totalProcessed),
            members));
    }

    [HttpPost]
    [RequirePermission(Permissions.GroupsManage)]
    public async Task<ActionResult<GroupSummaryDto>> Create([FromBody] SaveGroupRequest request)
    {
        var code = request.GroupCode.Trim().ToUpperInvariant();
        var name = request.GroupName.Trim();

        if (await db.Groups.AnyAsync(g => g.GroupCode == code || g.GroupName.ToLower() == name.ToLower()))
        {
            return Conflict(new { message = "A group with this code or name already exists." });
        }

        var group = new AgriculturalGroup
        {
            GroupCode = code,
            GroupName = name,
            Description = request.Description.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        db.Groups.Add(group);
        await db.SaveChangesAsync();

        var (userId, username) = AuditService.GetActor(User);
        await auditService.LogAsync(userId, username, "CREATE_GROUP", "AgriculturalGroup", group.GroupId.ToString(),
            $"Created group '{group.GroupCode} - {group.GroupName}'.");

        return CreatedAtAction(nameof(GetById), new { id = group.GroupId }, new GroupSummaryDto(
            group.GroupId, group.GroupCode, group.GroupName, group.Description, group.IsActive,
            0, 0, 0m, 0m, 0m, 0m));
    }

    [HttpPut("{id:int}")]
    [RequirePermission(Permissions.GroupsManage)]
    public async Task<ActionResult<GroupSummaryDto>> Update(int id, [FromBody] SaveGroupRequest request)
    {
        var group = await db.Groups.Include(g => g.Members).FirstOrDefaultAsync(g => g.GroupId == id);
        if (group is null)
        {
            return NotFound(new { message = "Agricultural group not found." });
        }

        var code = request.GroupCode.Trim().ToUpperInvariant();
        var name = request.GroupName.Trim();

        var duplicate = await db.Groups.AnyAsync(g =>
            g.GroupId != id && (g.GroupCode == code || g.GroupName.ToLower() == name.ToLower()));
        if (duplicate)
        {
            return Conflict(new { message = "Another group with this code or name already exists." });
        }

        var previousName = group.GroupName;
        group.GroupCode = code;
        group.GroupName = name;
        group.Description = request.Description.Trim();
        group.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();

        var (userId, username) = AuditService.GetActor(User);
        await auditService.LogAsync(userId, username, "UPDATE_GROUP", "AgriculturalGroup", group.GroupId.ToString(),
            $"Updated group '{previousName}' -> '{group.GroupCode} - {group.GroupName}'.");

        return Ok(new GroupSummaryDto(
            group.GroupId, group.GroupCode, group.GroupName, group.Description, group.IsActive,
            group.Members.Count, group.Members.Count(m => m.IsActive), 0m, 0m, 0m, 0m));
    }

    [HttpPatch("{id:int}/status")]
    [RequirePermission(Permissions.GroupsManage)]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateStatusRequest request)
    {
        var group = await db.Groups.FindAsync(id);
        if (group is null)
        {
            return NotFound(new { message = "Agricultural group not found." });
        }

        group.IsActive = request.IsActive;
        group.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        var (userId, username) = AuditService.GetActor(User);
        await auditService.LogAsync(userId, username, "TOGGLE_GROUP_STATUS", "AgriculturalGroup", group.GroupId.ToString(),
            $"Set group '{group.GroupName}' IsActive={group.IsActive}.");

        return NoContent();
    }

    [HttpPost("{id:int}/members")]
    [RequirePermission(Permissions.MembersManage)]
    public async Task<ActionResult<MemberDto>> AddMember(int id, [FromBody] SaveMemberRequest request)
    {
        var group = await db.Groups.FindAsync(id);
        if (group is null)
        {
            return NotFound(new { message = "Agricultural group not found." });
        }

        var member = new Member
        {
            GroupId = id,
            FullName = request.FullName.Trim(),
            MemberCode = string.IsNullOrWhiteSpace(request.MemberCode)
                ? $"{group.GroupCode}-M{DateTime.UtcNow:HHmmss}"
                : request.MemberCode.Trim().ToUpperInvariant(),
            Phone = request.Phone.Trim(),
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        db.Members.Add(member);
        await db.SaveChangesAsync();

        var (userId, username) = AuditService.GetActor(User);
        await auditService.LogAsync(userId, username, "ADD_MEMBER", "Member", member.MemberId.ToString(),
            $"Added member '{member.FullName}' to group '{group.GroupName}'.");

        return Ok(new MemberDto(
            member.MemberId, member.GroupId, member.FullName, member.MemberCode, member.Phone, member.IsActive, member.CreatedAt));
    }

    [HttpPut("{id:int}/members/{memberId:int}")]
    [RequirePermission(Permissions.MembersManage)]
    public async Task<ActionResult<MemberDto>> UpdateMember(int id, int memberId, [FromBody] SaveMemberRequest request)
    {
        var member = await db.Members.FirstOrDefaultAsync(m => m.GroupId == id && m.MemberId == memberId);
        if (member is null)
        {
            return NotFound(new { message = "Group member not found." });
        }

        member.FullName = request.FullName.Trim();
        member.MemberCode = request.MemberCode.Trim().ToUpperInvariant();
        member.Phone = request.Phone.Trim();
        member.IsActive = request.IsActive;
        member.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();

        var (userId, username) = AuditService.GetActor(User);
        await auditService.LogAsync(userId, username, "UPDATE_MEMBER", "Member", member.MemberId.ToString(),
            $"Updated member '{member.FullName}' (IsActive={member.IsActive}) in GroupId={id}.");

        return Ok(new MemberDto(
            member.MemberId, member.GroupId, member.FullName, member.MemberCode, member.Phone, member.IsActive, member.CreatedAt));
    }
}
