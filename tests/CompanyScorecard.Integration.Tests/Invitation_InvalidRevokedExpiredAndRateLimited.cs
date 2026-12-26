using System.Net;
using System.Net.Http.Json;

namespace CompanyScorecard.Integration.Tests;

public class Invitation_InvalidRevokedExpiredAndRateLimited : IAsyncLifetime
{
    private readonly IdentityTestHost _host = new();

    public Task InitializeAsync() => _host.InitializeAsync();

    public Task DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task Invitation_InvalidRevokedAndRateLimited_RefuseWithoutCreatingAccount()
    {
        var ownerClient = _host.CreateClient();
        var created = await IdentityApi.CreateOrganizationAsync(ownerClient, "Boreas", "Ada", "ada@example.com", "password1");
        var ownerSession = await created.Content.ReadFromJsonAsync<SessionBody>();
        IdentityTestHost.UseBearer(ownerClient, ownerSession!.AccessToken);

        var unknown = await ownerClient.GetAsync("/invites/not-a-real-token");
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);

        var invite = await ownerClient.PostAsJsonAsync("/invitations", new { email = "can@example.com", role = "Sales" });
        var inviteBody = await invite.Content.ReadFromJsonAsync<CreatedInviteBody>();
        var revoke = await ownerClient.PostAsync($"/invitations/{inviteBody!.Id}/revoke", content: null);
        Assert.Equal(HttpStatusCode.NoContent, revoke.StatusCode);
        var revokedPreview = await ownerClient.GetAsync(IdentityTestHost.InvitePath(inviteBody.Token));
        Assert.Equal(HttpStatusCode.NotFound, revokedPreview.StatusCode);

        var second = await ownerClient.PostAsJsonAsync("/invitations", new { email = "deniz@example.com", role = "Finance" });
        var secondBody = await second.Content.ReadFromJsonAsync<CreatedInviteBody>();
        var guest = _host.CreateClient();
        for (var i = 0; i < 5; i++)
        {
            var failed = await guest.PostAsJsonAsync($"{IdentityTestHost.InvitePath(secondBody!.Token)}/accept", new { name = "", password = "short" });
            Assert.Equal(HttpStatusCode.BadRequest, failed.StatusCode);
        }

        var locked = await guest.PostAsJsonAsync($"{IdentityTestHost.InvitePath(secondBody!.Token)}/accept", new { name = "Deniz", password = "password1" });
        Assert.Equal(HttpStatusCode.TooManyRequests, locked.StatusCode);
        var members = await ownerClient.GetFromJsonAsync<MembersBody>("/members");
        Assert.DoesNotContain(members!.Members, member => member.Email == "deniz@example.com");
    }
}
