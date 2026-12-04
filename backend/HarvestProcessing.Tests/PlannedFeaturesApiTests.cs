using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using HarvestProcessing.Api.Dtos;

namespace HarvestProcessing.Tests;

public class PlannedFeaturesApiTests : IClassFixture<CustomWebAppFactory>
{
    private readonly CustomWebAppFactory _factory;

    public PlannedFeaturesApiTests(CustomWebAppFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync(
        string username,
        string password = "Harvest@2026")
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(username, password));
        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login!.Token);
        return client;
    }

    [Fact]
    public async Task AdminCanResetPassword_AndNewPasswordAuthenticates()
    {
        var admin = await CreateAuthenticatedClientAsync("admin");
        var roles = await admin.GetFromJsonAsync<List<RoleDto>>("/api/roles");
        Assert.NotNull(roles);
        var roleId = roles!.First().RoleId;
        var username = $"reset-{Guid.NewGuid():N}"[..20];

        var createResponse = await admin.PostAsJsonAsync(
            "/api/users",
            new CreateUserRequest(
                username,
                "Password Reset Test",
                "Initial@2026",
                [roleId]));
        createResponse.EnsureSuccessStatusCode();
        var user = await createResponse.Content.ReadFromJsonAsync<UserSummaryDto>();
        Assert.NotNull(user);

        var resetResponse = await admin.PostAsJsonAsync(
            $"/api/users/{user!.UserId}/reset-password",
            new ResetPasswordRequest("Changed@2026"));
        Assert.Equal(HttpStatusCode.NoContent, resetResponse.StatusCode);

        var anonymous = _factory.CreateClient();
        var oldLogin = await anonymous.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(username, "Initial@2026"));
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);

        var newLogin = await anonymous.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(username, "Changed@2026"));
        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);
    }

    [Fact]
    public async Task DashboardDateRange_AndMonthlyAnnualExportsUseSelectedPeriod()
    {
        var admin = await CreateAuthenticatedClientAsync("admin");
        var harvester = await CreateAuthenticatedClientAsync("harvester");
        var manager = await CreateAuthenticatedClientAsync("manager");
        var suffix = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();

        var groupResponse = await admin.PostAsJsonAsync(
            "/api/groups",
            new SaveGroupRequest($"R-{suffix}", $"Reporting Group {suffix}", "Date range test"));
        groupResponse.EnsureSuccessStatusCode();
        var group = await groupResponse.Content.ReadFromJsonAsync<GroupSummaryDto>();
        Assert.NotNull(group);

        var reportDate = new DateOnly(2040, 6, 15);
        var harvestResponse = await harvester.PostAsJsonAsync(
            "/api/harvests",
            new CreateHarvestRequest(group!.GroupId, reportDate, 42m, "Report range test", false));
        harvestResponse.EnsureSuccessStatusCode();

        var dashboard = await manager.GetFromJsonAsync<DashboardSummaryDto>(
            "/api/reports/dashboard?fromDate=2040-06-15&toDate=2040-06-15");
        Assert.NotNull(dashboard);
        Assert.Equal(42m, dashboard!.PeriodTotalHarvestedKg);

        var invalidRange = await manager.GetAsync(
            "/api/reports/dashboard?fromDate=2040-06-16&toDate=2040-06-15");
        Assert.Equal(HttpStatusCode.BadRequest, invalidRange.StatusCode);

        var monthlyResponse = await manager.GetAsync(
            $"/api/reports/export?type=monthly&year=2040&groupId={group.GroupId}");
        monthlyResponse.EnsureSuccessStatusCode();
        var monthlyCsv = await monthlyResponse.Content.ReadAsStringAsync();
        Assert.Contains("Year,Month,Scope,TotalHarvestedKG", monthlyCsv);
        Assert.Contains($"2040,Jun,Reporting Group {suffix},42.00", monthlyCsv);

        var annualResponse = await manager.GetAsync(
            "/api/reports/export?type=annual&year=2040");
        annualResponse.EnsureSuccessStatusCode();
        var annualCsv = await annualResponse.Content.ReadAsStringAsync();
        Assert.Contains("Section,Label,TotalHarvestedKG", annualCsv);
        Assert.Contains($"Group,R-{suffix} - Reporting Group {suffix},42.00", annualCsv);
    }
}
