using System.Net;
using System.Net.Http.Json;

namespace CompanyScorecard.Integration.Tests;

public class MemberRole_ChangeRefreshAndLastOwner : IAsyncLifetime
{
    private readonly IdentityTestHost _host = new();

    public Task InitializeAsync() => _host.InitializeAsync();

    public Task DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task MemberRole_ChangeRefreshAndLastOwner_EnforcesRules()
    {
        var ownerClient = _host.CreateClient();
        var created = await IdentityApi.CreateOrganizationAsync(ownerClient, "Boreas", "Ada", "ada@example.com", "password1");
        var ownerSession = await created.Content.ReadFromJsonAsync<SessionBody>();
        IdentityTestHost.UseBearer(ownerClient, ownerSession!.AccessToken);
        var members = await ownerClient.GetFromJsonAsync<MembersBody>("/members");
        var ownerId = members!.Members.Single(member => member.Role == "Owner").Id;

        var lastOwner = await ownerClient.PostAsJsonAsync($"/members/{ownerId}/role", new { role = "Viewer" });
        Assert.Equal(HttpStatusCode.Conflict, lastOwner.StatusCode);

        var inviteOwner = await ownerClient.PostAsJsonAsync("/invitations", new { email = "beste@example.com", role = "Owner" });
        var inviteBody = await inviteOwner.Content.ReadFromJsonAsync<CreatedInviteBody>();
        var second = _host.CreateClient();
        var accepted = await second.PostAsJsonAsync($"{IdentityTestHost.InvitePath(inviteBody!.Token)}/accept", new { name = "Beste", password = "password1" });
        var secondSession = await accepted.Content.ReadFromJsonAsync<SessionBody>();
        Assert.Equal("Owner", secondSession?.Role);

        var inviteSales = await ownerClient.PostAsJsonAsync("/invitations", new { email = "can@example.com", role = "Sales" });
        var salesInvite = await inviteSales.Content.ReadFromJsonAsync<CreatedInviteBody>();
        var sales = _host.CreateClient();
        var salesAccepted = await sales.PostAsJsonAsync($"{IdentityTestHost.InvitePath(salesInvite!.Token)}/accept", new { name = "Can", password = "password1" });
        var salesSession = await salesAccepted.Content.ReadFromJsonAsync<SessionBody>();
        IdentityTestHost.UseBearer(sales, salesSession!.AccessToken);

        var listed = await ownerClient.GetFromJsonAsync<MembersBody>("/members");
        var salesId = listed!.Members.Single(member => member.Email == "can@example.com").Id;
        var promote = await ownerClient.PostAsJsonAsync($"/members/{salesId}/role", new { role = "Owner" });
        Assert.Equal(HttpStatusCode.OK, promote.StatusCode);
        var staleMembers = await sales.GetAsync("/members");
        Assert.Equal(HttpStatusCode.NotFound, staleMembers.StatusCode);

        var refreshedOwner = await sales.PostAsync("/session/refresh", content: null);
        var ownerAfterRefresh = await refreshedOwner.Content.ReadFromJsonAsync<SessionBody>();
        Assert.Equal("Owner", ownerAfterRefresh?.Role);
        IdentityTestHost.UseBearer(sales, ownerAfterRefresh!.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await sales.GetAsync("/members")).StatusCode);

        var demote = await ownerClient.PostAsJsonAsync($"/members/{salesId}/role", new { role = "Finance" });
        Assert.Equal(HttpStatusCode.OK, demote.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await sales.GetAsync("/members")).StatusCode);

        var stale = await sales.GetAsync("/organization");
        Assert.Equal(HttpStatusCode.OK, stale.StatusCode);
        var refreshed = await sales.PostAsync("/session/refresh", content: null);
        var refreshedSession = await refreshed.Content.ReadFromJsonAsync<SessionBody>();
        Assert.Equal("Finance", refreshedSession?.Role);
        IdentityTestHost.UseBearer(sales, refreshedSession!.AccessToken);
        Assert.Equal(HttpStatusCode.NotFound, (await sales.GetAsync("/members")).StatusCode);
    }
}
