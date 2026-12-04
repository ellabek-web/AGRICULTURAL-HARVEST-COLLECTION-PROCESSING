using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using HarvestProcessing.Api.Dtos;

namespace HarvestProcessing.Tests;

public class ProcessingUpdateApiTests : IClassFixture<CustomWebAppFactory>
{
    private readonly CustomWebAppFactory _factory;

    public ProcessingUpdateApiTests(CustomWebAppFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync(string username)
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(username, "Harvest@2026"));

        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login!.Token);
        return client;
    }

    [Fact]
    public async Task SupervisorCanCorrectProcessing_WithinHarvestBalance_AndChangeIsAudited()
    {
        var harvester = await CreateAuthenticatedClientAsync("harvester");
        var processor = await CreateAuthenticatedClientAsync("processor");
        var supervisor = await CreateAuthenticatedClientAsync("supervisor");
        var admin = await CreateAuthenticatedClientAsync("admin");
        var testDate = new DateOnly(2026, 12, 1);

        var harvestResponse = await harvester.PostAsJsonAsync(
            "/api/harvests",
            new CreateHarvestRequest(3, testDate, 100m, "Processing correction test", false));
        harvestResponse.EnsureSuccessStatusCode();
        var harvest = await harvestResponse.Content.ReadFromJsonAsync<HarvestDto>();
        Assert.NotNull(harvest);

        var firstResponse = await processor.PostAsJsonAsync(
            "/api/processing",
            new CreateProcessingRequest(
                harvest!.HarvestId,
                testDate,
                35m,
                5m,
                "Damaged leaves",
                testDate,
                "Composted"));
        firstResponse.EnsureSuccessStatusCode();
        var firstBatch = await firstResponse.Content.ReadFromJsonAsync<ProcessingDto>();
        Assert.NotNull(firstBatch);

        var secondResponse = await processor.PostAsJsonAsync(
            "/api/processing",
            new CreateProcessingRequest(
                harvest.HarvestId,
                testDate,
                40m,
                10m,
                "Stem debris",
                testDate,
                "Composted"));
        secondResponse.EnsureSuccessStatusCode();

        var registrarUpdate = await processor.PutAsJsonAsync(
            $"/api/processing/{firstBatch!.ProcessingId}",
            new UpdateProcessingRequest(testDate, 40m, 5m, "Correction", testDate, null));
        Assert.Equal(HttpStatusCode.Forbidden, registrarUpdate.StatusCode);

        var overAllocatedUpdate = await supervisor.PutAsJsonAsync(
            $"/api/processing/{firstBatch.ProcessingId}",
            new UpdateProcessingRequest(testDate, 51m, 0m, null, null, null));
        Assert.Equal(HttpStatusCode.BadRequest, overAllocatedUpdate.StatusCode);

        var validUpdate = await supervisor.PutAsJsonAsync(
            $"/api/processing/{firstBatch.ProcessingId}",
            new UpdateProcessingRequest(testDate, 50m, 0m, null, null, null));
        Assert.Equal(HttpStatusCode.OK, validUpdate.StatusCode);

        var updated = await validUpdate.Content.ReadFromJsonAsync<ProcessingDto>();
        Assert.NotNull(updated);
        Assert.Equal(50m, updated!.CleanKg);
        Assert.Equal(0m, updated.RejectedKg);
        Assert.False(updated.IsDiscarded);
        Assert.Null(updated.RejectionReason);
        Assert.Null(updated.DisposalDate);
        Assert.Null(updated.DisposalNotes);
        Assert.Equal(firstBatch.RecordedByUserId, updated.RecordedByUserId);

        var completedHarvest =
            await harvester.GetFromJsonAsync<HarvestDto>($"/api/harvests/{harvest.HarvestId}");
        Assert.NotNull(completedHarvest);
        Assert.Equal("Completed", completedHarvest!.Status);
        Assert.Equal(0m, completedHarvest.RemainingKg);

        var logs = await admin.GetFromJsonAsync<List<AuditLogDto>>("/api/audit-logs");
        Assert.NotNull(logs);
        Assert.Contains(
            logs!,
            log => log.Action == "UPDATE_PROCESSING"
                && log.EntityId == firstBatch.ProcessingId.ToString());
    }
}
