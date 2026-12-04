using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using HarvestProcessing.Api.Data;
using HarvestProcessing.Api.Dtos;
using HarvestProcessing.Api.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HarvestProcessing.Tests;

public class CustomWebAppFactory : WebApplicationFactory<Program>, IDisposable
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"harvest_test_{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            var descriptors = services
                .Where(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>)
                         || d.ServiceType == typeof(AppDbContext))
                .ToList();
            foreach (var d in descriptors)
            {
                services.Remove(d);
            }

            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlite($"Data Source={_dbPath}"));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && File.Exists(_dbPath))
        {
            try { File.Delete(_dbPath); } catch { /* ignore file lock on cleanup */ }
        }
    }
}

public class HarvestApiTests : IClassFixture<CustomWebAppFactory>
{
    private readonly CustomWebAppFactory _factory;

    public HarvestApiTests(CustomWebAppFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync(string username, string password = "Harvest@2026")
    {
        var client = _factory.CreateClient();
        var loginResp = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(username, password));
        loginResp.EnsureSuccessStatusCode();
        var payload = await loginResp.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(payload);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", payload!.Token);
        return client;
    }

    [Fact]
    public async Task SeededSystem_HasSixGroups_AndRoleBasedAuthWorks()
    {
        var harvester = await CreateAuthenticatedClientAsync("harvester");
        var groups = await harvester.GetFromJsonAsync<List<GroupSummaryDto>>("/api/groups");
        Assert.NotNull(groups);
        Assert.True(groups!.Count >= 6);

        // Harvest Registrar should be forbidden from managing users or creating processing batches
        var forbiddenUsers = await harvester.GetAsync("/api/users");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenUsers.StatusCode);

        var forbiddenProc = await harvester.PostAsJsonAsync("/api/processing",
            new CreateProcessingRequest(1, DateOnly.FromDateTime(DateTime.UtcNow), 10m, 0m, null, null, null));
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenProc.StatusCode);
    }

    [Fact]
    public async Task HarvestRegistration_EnforcesBusinessRules_AndDuplicateConfirmation()
    {
        var harvester = await CreateAuthenticatedClientAsync("harvester");
        var testDate = new DateOnly(2026, 11, 15);

        // BR-02: Quantity must be > 0
        var zeroResp = await harvester.PostAsJsonAsync("/api/harvests",
            new CreateHarvestRequest(1, testDate, 0m, "Invalid zero", false));
        Assert.Equal(HttpStatusCode.BadRequest, zeroResp.StatusCode);

        // BR-01: Must belong to existing group
        var missingGroupResp = await harvester.PostAsJsonAsync("/api/harvests",
            new CreateHarvestRequest(9999, testDate, 25m, "Missing group", false));
        Assert.Equal(HttpStatusCode.BadRequest, missingGroupResp.StatusCode);

        // Valid first harvest
        var firstResp = await harvester.PostAsJsonAsync("/api/harvests",
            new CreateHarvestRequest(1, testDate, 50m, "First daily harvest", false));
        Assert.Equal(HttpStatusCode.Created, firstResp.StatusCode);
        var created = await firstResp.Content.ReadFromJsonAsync<HarvestDto>();
        Assert.NotNull(created);
        Assert.StartsWith("HRV-20261115-", created!.TransactionRef);
        Assert.Equal("Pending", created.Status);
        Assert.Equal(50m, created.RemainingKg);

        // Duplicate entry same group & date without confirmation -> 409 Conflict warning
        var dupWarnResp = await harvester.PostAsJsonAsync("/api/harvests",
            new CreateHarvestRequest(1, testDate, 20m, "Second delivery", false));
        Assert.Equal(HttpStatusCode.Conflict, dupWarnResp.StatusCode);

        // Confirming duplicate allows saving additional harvest
        var dupConfirmedResp = await harvester.PostAsJsonAsync("/api/harvests",
            new CreateHarvestRequest(1, testDate, 20m, "Confirmed second delivery", true));
        Assert.Equal(HttpStatusCode.Created, dupConfirmedResp.StatusCode);
        var second = await dupConfirmedResp.Content.ReadFromJsonAsync<HarvestDto>();
        Assert.True(second!.DuplicateConfirmed);
    }

    [Fact]
    public async Task MultiBatchProcessing_TracksPartialAndCompletedStatus_AndEnforcesRejectionRules()
    {
        var harvester = await CreateAuthenticatedClientAsync("harvester");
        var processor = await CreateAuthenticatedClientAsync("processor");
        var testDate = new DateOnly(2026, 11, 20);

        // Register 100 KG harvest
        var hResp = await harvester.PostAsJsonAsync("/api/harvests",
            new CreateHarvestRequest(2, testDate, 100m, "Multi-batch test", false));
        hResp.EnsureSuccessStatusCode();
        var harvest = await hResp.Content.ReadFromJsonAsync<HarvestDto>();
        Assert.NotNull(harvest);

        // Rejected > 0 without reason -> BadRequest
        var missingReason = await processor.PostAsJsonAsync("/api/processing",
            new CreateProcessingRequest(harvest!.HarvestId, testDate, 30m, 10m, "", null, null));
        Assert.Equal(HttpStatusCode.BadRequest, missingReason.StatusCode);

        // Batch 1: 30 KG clean + 20 KG rejected = 50 KG processed (60% eff, 40% rej)
        var batch1Resp = await processor.PostAsJsonAsync("/api/processing",
            new CreateProcessingRequest(harvest.HarvestId, testDate, 30m, 20m, "Soil and stem debris", testDate, null));
        Assert.Equal(HttpStatusCode.Created, batch1Resp.StatusCode);
        var batch1 = await batch1Resp.Content.ReadFromJsonAsync<ProcessingDto>();
        Assert.NotNull(batch1);
        Assert.Equal(60m, batch1!.CleaningEfficiencyPercent);
        Assert.Equal(40m, batch1.RejectionRatePercent);
        Assert.True(batch1.IsDiscarded);

        var midHarvest = await harvester.GetFromJsonAsync<HarvestDto>($"/api/harvests/{harvest.HarvestId}");
        Assert.Equal("PartiallyProcessed", midHarvest!.Status);
        Assert.Equal(50m, midHarvest.RemainingKg);

        // Exceeding remaining 50 KG -> BadRequest (BR-06)
        var overResp = await processor.PostAsJsonAsync("/api/processing",
            new CreateProcessingRequest(harvest.HarvestId, testDate, 45m, 10m, "Overflow", testDate, null));
        Assert.Equal(HttpStatusCode.BadRequest, overResp.StatusCode);

        // Batch 2: remaining 50 KG (45 clean + 5 rejected) -> Completed
        var batch2Resp = await processor.PostAsJsonAsync("/api/processing",
            new CreateProcessingRequest(harvest.HarvestId, testDate, 45m, 5m, "Damaged leaves", testDate, null));
        Assert.Equal(HttpStatusCode.Created, batch2Resp.StatusCode);

        var doneHarvest = await harvester.GetFromJsonAsync<HarvestDto>($"/api/harvests/{harvest.HarvestId}");
        Assert.Equal("Completed", doneHarvest!.Status);
        Assert.Equal(0m, doneHarvest.RemainingKg);
        Assert.Equal(75m, doneHarvest.CleanKg);
        Assert.Equal(25m, doneHarvest.RejectedKg);
    }

    [Fact]
    public async Task AdminCanUpdateRolePermissions_AndReportsExportCsv()
    {
        var admin = await CreateAuthenticatedClientAsync("admin");
        var roles = await admin.GetFromJsonAsync<List<RoleDto>>("/api/roles");
        Assert.NotNull(roles);
        Assert.Equal(5, roles!.Count);

        var managerRole = roles.First(r => r.RoleName == RoleNames.Management);
        var updatedPerms = managerRole.Permissions.ToList();
        var permResp = await admin.PutAsJsonAsync($"/api/roles/{managerRole.RoleId}/permissions",
            new UpdateRolePermissionsRequest(updatedPerms));
        permResp.EnsureSuccessStatusCode();

        var manager = await CreateAuthenticatedClientAsync("manager");
        var comparison = await manager.GetFromJsonAsync<List<GroupProductionRowDto>>("/api/reports/comparison");
        Assert.NotNull(comparison);
        Assert.True(comparison!.Count >= 6);

        var csvResp = await manager.GetAsync("/api/reports/export?type=comparison");
        csvResp.EnsureSuccessStatusCode();
        var csvText = await csvResp.Content.ReadAsStringAsync();
        Assert.Contains("GroupCode,GroupName,HarvestTransactions", csvText);
        Assert.Contains("GRP-01", csvText);

        var logs = await admin.GetFromJsonAsync<List<AuditLogDto>>("/api/audit-logs");
        Assert.NotNull(logs);
        Assert.Contains(logs!, l => l.Action == "UPDATE_ROLE_PERMISSIONS");
    }
}
