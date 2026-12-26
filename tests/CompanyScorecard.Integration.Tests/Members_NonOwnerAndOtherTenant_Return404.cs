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
        var invite = await ownerA.PostAsJsonAsync("/invitations", new { email = "can@example.com", role = "Sales" });
        var inviteBody = await invite.Content.ReadFromJsonAsync<CreatedInviteBody>();

        var sales = _host.CreateClient();
        var accepted = await sales.PostAsJsonAsync($"{IdentityTestHost.InvitePath(inviteBody!.Token)}/accept", new { name = "Can", password = "password1" });
        var salesSession = await accepted.Content.ReadFromJsonAsync<SessionBody>();
        IdentityTestHost.UseBearer(sales, salesSession!.AccessToken);

        var salesList = await sales.GetAsync("/members");
        var salesBody = await salesList.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.NotFound, salesList.StatusCode);
        Assert.DoesNotContain("ada@example.com", salesBody, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NotFound, (await sales.PostAsJsonAsync("/invitations", new { email = "x@example.com", role = "Viewer" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await sales.PostAsync($"/invitations/{inviteBody.Id}/revoke", content: null)).StatusCode);

        var unsigned = _host.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await unsigned.GetAsync("/members")).StatusCode);

        var ownerB = _host.CreateClient();
        var createdB = await IdentityApi.CreateOrganizationAsync(ownerB, "Notus", "Bea", "bea@example.com", "password1");
        var sessionB = await createdB.Content.ReadFromJsonAsync<SessionBody>();
        IdentityTestHost.UseBearer(ownerB, sessionB!.AccessToken);
        var cross = await ownerA.GetAsync("/members");
        var own = await ownerA.GetFromJsonAsync<MembersBody>("/members");
        Assert.DoesNotContain(own!.Members, member => member.Email == "bea@example.com");
        Assert.Equal(HttpStatusCode.OK, cross.StatusCode);

        var previewB = await ownerB.GetAsync(IdentityTestHost.InvitePath(inviteBody.Token));
        Assert.Equal(HttpStatusCode.NotFound, previewB.StatusCode);
    }
}
