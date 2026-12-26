using System.Net;
using System.Net.Http.Json;

namespace CompanyScorecard.Integration.Tests;

public class Members_NonOwnerAndOtherTenant_Return404 : IAsyncLifetime
{
    private readonly IdentityTestHost _host = new();

    public Task InitializeAsync() => _host.InitializeAsync();

    public Task DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task Members_NonOwnerAndOtherTenant_Return404_WithoutMemberData()
    {
        var ownerA = _host.CreateClient();
        var createdA = await IdentityApi.CreateOrganizationAsync(ownerA, "Boreas", "Ada", "ada@example.com", "password1");
        var sessionA = await createdA.Content.ReadFromJsonAsync<SessionBody>();
        IdentityTestHost.UseBearer(ownerA, sessionA!.AccessToken);
        var salesInvite = await ownerA.PostAsJsonAsync("/invitations", new { email = "can@example.com", role = "Sales" });
        var salesInviteBody = await salesInvite.Content.ReadFromJsonAsync<CreatedInviteBody>();

        var sales = _host.CreateClient();
        var accepted = await sales.PostAsJsonAsync($"{IdentityTestHost.InvitePath(salesInviteBody!.Token)}/accept", new { name = "Can", password = "password1" });
        var salesSession = await accepted.Content.ReadFromJsonAsync<SessionBody>();
        IdentityTestHost.UseBearer(sales, salesSession!.AccessToken);

        var salesList = await sales.GetAsync("/members");
        var salesBody = await salesList.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.NotFound, salesList.StatusCode);
        Assert.DoesNotContain("ada@example.com", salesBody, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NotFound, (await sales.PostAsJsonAsync("/invitations", new { email = "x@example.com", role = "Viewer" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await sales.PostAsync($"/invitations/{salesInviteBody.Id}/revoke", content: null)).StatusCode);
        var ownerMembers = await ownerA.GetFromJsonAsync<MembersBody>("/members");
        var salesMemberId = ownerMembers!.Members.Single(member => member.Email == "can@example.com").Id;
        var salesRoleChange = await sales.PostAsJsonAsync($"/members/{salesMemberId}/role", new { role = "Viewer" });
        var salesRoleBody = await salesRoleChange.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.NotFound, salesRoleChange.StatusCode);
        Assert.DoesNotContain("ada@example.com", salesRoleBody, StringComparison.Ordinal);
        Assert.DoesNotContain("can@example.com", salesRoleBody, StringComparison.Ordinal);

        var unsigned = _host.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await unsigned.GetAsync("/members")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await unsigned.PostAsJsonAsync("/invitations", new { email = "x@example.com", role = "Viewer" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await unsigned.PostAsync($"/invitations/{salesInviteBody.Id}/revoke", content: null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await unsigned.PostAsJsonAsync($"/members/{salesMemberId}/role", new { role = "Viewer" })).StatusCode);
        var unsignedBody = await (await unsigned.GetAsync("/members")).Content.ReadAsStringAsync();
        Assert.DoesNotContain("ada@example.com", unsignedBody, StringComparison.Ordinal);

        var pendingInvite = await ownerA.PostAsJsonAsync("/invitations", new { email = "deniz@example.com", role = "Finance" });
        var pendingBody = await pendingInvite.Content.ReadFromJsonAsync<CreatedInviteBody>();
        Assert.Equal(HttpStatusCode.OK, pendingInvite.StatusCode);

        var ownerB = _host.CreateClient();
        var createdB = await IdentityApi.CreateOrganizationAsync(ownerB, "Notus", "Bea", "bea@example.com", "password1");
        var sessionB = await createdB.Content.ReadFromJsonAsync<SessionBody>();
        IdentityTestHost.UseBearer(ownerB, sessionB!.AccessToken);

        var membersA = await ownerA.GetFromJsonAsync<MembersBody>("/members");
        Assert.Contains(membersA!.PendingInvitations, invite => invite.Email == "deniz@example.com" && invite.Token == pendingBody!.Token);
        Assert.DoesNotContain(membersA.Members, member => member.Email == "bea@example.com");
        Assert.DoesNotContain(membersA.Members, member => member.Email == "deniz@example.com");

        var membersBBefore = await ownerB.GetAsync("/members");
        var membersBBeforeBody = await membersBBefore.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, membersBBefore.StatusCode);
        Assert.DoesNotContain("ada@example.com", membersBBeforeBody, StringComparison.Ordinal);
        Assert.DoesNotContain("deniz@example.com", membersBBeforeBody, StringComparison.Ordinal);
        Assert.DoesNotContain("Boreas", membersBBeforeBody, StringComparison.Ordinal);

        var revokeBInviteFromA = await ownerB.PostAsJsonAsync("/invitations", new { email = "efe@example.com", role = "Viewer" });
        var bInvite = await revokeBInviteFromA.Content.ReadFromJsonAsync<CreatedInviteBody>();
        var aRevokesB = await ownerA.PostAsync($"/invitations/{bInvite!.Id}/revoke", content: null);
        var aRevokesBBody = await aRevokesB.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.NotFound, aRevokesB.StatusCode);
        Assert.DoesNotContain("Notus", aRevokesBBody, StringComparison.Ordinal);
        Assert.DoesNotContain("efe@example.com", aRevokesBBody, StringComparison.Ordinal);
        var membersBAfterRevokeAttempt = await ownerB.GetFromJsonAsync<MembersBody>("/members");
        Assert.Contains(membersBAfterRevokeAttempt!.PendingInvitations, invite => invite.Email == "efe@example.com");

        var guest = _host.CreateClient();
        var joined = await guest.PostAsJsonAsync($"{IdentityTestHost.InvitePath(pendingBody!.Token)}/accept", new { name = "Deniz", password = "password1" });
        var joinedSession = await joined.Content.ReadFromJsonAsync<SessionBody>();
        Assert.Equal(HttpStatusCode.OK, joined.StatusCode);
        Assert.Equal(sessionA.TenantId, joinedSession!.TenantId);
        Assert.Equal("Boreas", joinedSession.OrganizationName);
        Assert.NotEqual(sessionB.TenantId, joinedSession.TenantId);

        var membersAAfter = await ownerA.GetFromJsonAsync<MembersBody>("/members");
        Assert.Contains(membersAAfter!.Members, member => member.Email == "deniz@example.com" && member.Role == "Finance");
        Assert.DoesNotContain(membersAAfter.PendingInvitations, invite => invite.Email == "deniz@example.com");

        var membersBAfter = await ownerB.GetFromJsonAsync<MembersBody>("/members");
        Assert.DoesNotContain(membersBAfter!.Members, member => member.Email == "deniz@example.com");
        Assert.Contains(membersBAfter.Members, member => member.Email == "bea@example.com");
    }
}
