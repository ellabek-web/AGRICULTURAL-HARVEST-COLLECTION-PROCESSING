using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using HarvestProcessing.Api.Dtos;

namespace HarvestProcessing.Tests;

public class AuthAndGroupApiTests : IClassFixture<CustomWebAppFactory>
{
    private readonly CustomWebAppFactory _factory;

    public AuthAndGroupApiTests(CustomWebAppFactory factory)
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
    public async Task Authentication_RejectsInvalidRequests_AndReturnsCurrentProfile()
    {
        var anonymous = _factory.CreateClient();

        var protectedResponse = await anonymous.GetAsync("/api/groups");
        Assert.Equal(HttpStatusCode.Unauthorized, protectedResponse.StatusCode);

        var invalidLogin = await anonymous.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("admin", "incorrect-password"));
        Assert.Equal(HttpStatusCode.Unauthorized, invalidLogin.StatusCode);

        var admin = await CreateAuthenticatedClientAsync("admin");
        var profile = await admin.GetFromJsonAsync<UserProfileDto>("/api/auth/me");

        Assert.NotNull(profile);
        Assert.Equal("admin", profile!.Username);
        Assert.True(profile.IsActive);
        Assert.Contains("System Administrator", profile.Roles);
        Assert.Contains("users.manage", profile.Permissions);
    }

    [Fact]
    public async Task Admin_CanManageGroupAndMember_AndActiveFilterReflectsStatus()
    {
        var admin = await CreateAuthenticatedClientAsync("admin");

        var seededGroup = await admin.GetFromJsonAsync<GroupDetailDto>("/api/groups/1");
        Assert.NotNull(seededGroup);
        var seededMember = seededGroup!.Members.First();
        var promoteResponse = await admin.PutAsJsonAsync(
            $"/api/groups/1/members/{seededMember.MemberId}",
            new SaveMemberRequest(
                seededMember.FullName,
                seededMember.MemberCode,
                seededMember.Phone,
                seededMember.IsActive,
                Email: "",
                Address: seededMember.Address,
                IdentificationNumber: seededMember.IdentificationNumber,
                JoinedDate: seededMember.JoinedDate,
                Notes: seededMember.Notes,
                IsGroupLeader: true));
        Assert.Equal(HttpStatusCode.OK, promoteResponse.StatusCode);

        var groupsAfterPromotion =
            await admin.GetFromJsonAsync<List<GroupSummaryDto>>("/api/groups");
        Assert.Equal(
            seededMember.FullName,
            groupsAfterPromotion!.Single(g => g.GroupId == 1).GroupLeaderName);

        var uniqueSuffix = Guid.NewGuid().ToString("N")[..8];
        var groupCode = $"TST-{uniqueSuffix[..4]}".ToUpperInvariant();
        var groupName = $"Integration Test Group {uniqueSuffix}";

        var createResponse = await admin.PostAsJsonAsync(
            "/api/groups",
            new SaveGroupRequest(groupCode, groupName, "Created by integration test"));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var group = await createResponse.Content.ReadFromJsonAsync<GroupSummaryDto>();
        Assert.NotNull(group);
        Assert.Equal(groupCode, group!.GroupCode);
        Assert.True(group.IsActive);

        var duplicateResponse = await admin.PostAsJsonAsync(
            "/api/groups",
            new SaveGroupRequest(groupCode, $"{groupName} Duplicate", ""));
        Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);

        // Existing clients may omit all newly-added optional member fields.
        var legacyMemberResponse = await admin.PostAsJsonAsync(
            $"/api/groups/{group.GroupId}/members",
            new
            {
                fullName = "Legacy Form Member",
                memberCode = $"{groupCode}-M00",
                phone = "+251900000099",
                isActive = true
            });
        Assert.Equal(HttpStatusCode.OK, legacyMemberResponse.StatusCode);

        var addMemberResponse = await admin.PostAsJsonAsync(
            $"/api/groups/{group.GroupId}/members",
            new SaveMemberRequest(
                "Test Member",
                $"{groupCode}-M01",
                "+251900000000",
                IsActive: true,
                Email: "leader@example.com",
                Address: "North Farm Zone",
                IdentificationNumber: "ID-LEADER-01",
                JoinedDate: new DateOnly(2026, 1, 15),
                Notes: "Founding member",
                IsGroupLeader: true));
        Assert.Equal(HttpStatusCode.OK, addMemberResponse.StatusCode);

        var member = await addMemberResponse.Content.ReadFromJsonAsync<MemberDto>();
        Assert.NotNull(member);
        Assert.Equal(group.GroupId, member!.GroupId);
        Assert.Equal("Test Member", member.FullName);
        Assert.True(member.IsGroupLeader);
        Assert.Equal("leader@example.com", member.Email);
        Assert.Equal("North Farm Zone", member.Address);
        Assert.Equal("ID-LEADER-01", member.IdentificationNumber);

        var secondLeaderResponse = await admin.PostAsJsonAsync(
            $"/api/groups/{group.GroupId}/members",
            new SaveMemberRequest(
                "Replacement Leader",
                $"{groupCode}-M02",
                "+251922222222",
                IsGroupLeader: true));
        secondLeaderResponse.EnsureSuccessStatusCode();
        var secondLeader = await secondLeaderResponse.Content.ReadFromJsonAsync<MemberDto>();
        Assert.NotNull(secondLeader);
        Assert.True(secondLeader!.IsGroupLeader);

        var detailWithLeader =
            await admin.GetFromJsonAsync<GroupDetailDto>($"/api/groups/{group.GroupId}");
        Assert.NotNull(detailWithLeader);
        Assert.False(detailWithLeader!.Members.Single(m => m.MemberId == member.MemberId).IsGroupLeader);
        Assert.True(detailWithLeader.Members.Single(m => m.MemberId == secondLeader.MemberId).IsGroupLeader);

        var updateMemberResponse = await admin.PutAsJsonAsync(
            $"/api/groups/{group.GroupId}/members/{member.MemberId}",
            new SaveMemberRequest("Updated Test Member", member.MemberCode, "+251911111111", false));
        Assert.Equal(HttpStatusCode.OK, updateMemberResponse.StatusCode);

        var updatedMember = await updateMemberResponse.Content.ReadFromJsonAsync<MemberDto>();
        Assert.NotNull(updatedMember);
        Assert.Equal("Updated Test Member", updatedMember!.FullName);
        Assert.False(updatedMember.IsActive);

        var statusResponse = await admin.PatchAsJsonAsync(
            $"/api/groups/{group.GroupId}/status",
            new UpdateStatusRequest(false));
        Assert.Equal(HttpStatusCode.NoContent, statusResponse.StatusCode);

        var activeGroups =
            await admin.GetFromJsonAsync<List<GroupSummaryDto>>("/api/groups?activeOnly=true");
        Assert.NotNull(activeGroups);
        Assert.DoesNotContain(activeGroups!, item => item.GroupId == group.GroupId);

        var groupDetail =
            await admin.GetFromJsonAsync<GroupDetailDto>($"/api/groups/{group.GroupId}");
        Assert.NotNull(groupDetail);
        Assert.False(groupDetail!.IsActive);
        Assert.Contains(groupDetail.Members, item => item.MemberId == member.MemberId);
    }
}
