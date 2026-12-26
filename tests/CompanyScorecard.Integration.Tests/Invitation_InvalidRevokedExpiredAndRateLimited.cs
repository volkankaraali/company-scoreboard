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
        var unknownBody = await unknown.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.DoesNotContain("Boreas", unknownBody, StringComparison.Ordinal);
        Assert.DoesNotContain("Exception", unknownBody, StringComparison.OrdinalIgnoreCase);

        var invite = await ownerClient.PostAsJsonAsync("/invitations", new { email = "can@example.com", role = "Sales" });
        var inviteBody = await invite.Content.ReadFromJsonAsync<CreatedInviteBody>();
        var revoke = await ownerClient.PostAsync($"/invitations/{inviteBody!.Id}/revoke", content: null);
        Assert.Equal(HttpStatusCode.NoContent, revoke.StatusCode);
        var revokedPreview = await ownerClient.GetAsync(IdentityTestHost.InvitePath(inviteBody.Token));
        var revokedBody = await revokedPreview.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.NotFound, revokedPreview.StatusCode);
        Assert.DoesNotContain("Boreas", revokedBody, StringComparison.Ordinal);

        var acceptHost = new IdentityTestHost();
        await acceptHost.InitializeAsync();
        try
        {
            var acceptOwner = acceptHost.CreateClient();
            var acceptOrg = await IdentityApi.CreateOrganizationAsync(acceptOwner, "Boreas", "Ada", "ada@example.com", "password1");
            var acceptSession = await acceptOrg.Content.ReadFromJsonAsync<SessionBody>();
            IdentityTestHost.UseBearer(acceptOwner, acceptSession!.AccessToken);
            var second = await acceptOwner.PostAsJsonAsync("/invitations", new { email = "deniz@example.com", role = "Finance" });
            var secondBody = await second.Content.ReadFromJsonAsync<CreatedInviteBody>();
            var guest = acceptHost.CreateClient();
            for (var i = 0; i < 5; i++)
            {
                var failed = await guest.PostAsJsonAsync($"{IdentityTestHost.InvitePath(secondBody!.Token)}/accept", new { name = "", password = "short" });
                Assert.Equal(HttpStatusCode.BadRequest, failed.StatusCode);
            }

            var locked = await guest.PostAsJsonAsync($"{IdentityTestHost.InvitePath(secondBody!.Token)}/accept", new { name = "Deniz", password = "password1" });
            var lockedBody = await locked.Content.ReadAsStringAsync();
            Assert.Equal(HttpStatusCode.TooManyRequests, locked.StatusCode);
            Assert.DoesNotContain("Exception", lockedBody, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Boreas", lockedBody, StringComparison.Ordinal);
            var members = await acceptOwner.GetFromJsonAsync<MembersBody>("/members");
            Assert.DoesNotContain(members!.Members, member => member.Email == "deniz@example.com");
        }
        finally
        {
            await acceptHost.DisposeAsync();
        }

        var previewHost = new IdentityTestHost();
        await previewHost.InitializeAsync();
        try
        {
            var previewGuest = previewHost.CreateClient();
            HttpStatusCode? fifth = null;
            HttpResponseMessage? lastPreview = null;
            for (var i = 0; i < 6; i++)
            {
                lastPreview = await previewGuest.GetAsync("/invites/guess-preview-token");
                if (i == 4)
                {
                    fifth = lastPreview.StatusCode;
                }
            }

            Assert.Equal(HttpStatusCode.NotFound, fifth);
            Assert.Equal(HttpStatusCode.TooManyRequests, lastPreview!.StatusCode);
            var previewBody = await lastPreview.Content.ReadAsStringAsync();
            Assert.DoesNotContain("Exception", previewBody, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Boreas", previewBody, StringComparison.Ordinal);
        }
        finally
        {
            await previewHost.DisposeAsync();
        }
    }
}
