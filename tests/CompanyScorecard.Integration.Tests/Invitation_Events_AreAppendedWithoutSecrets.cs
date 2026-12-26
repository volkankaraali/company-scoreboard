using System.Net.Http.Json;
using Npgsql;

namespace CompanyScorecard.Integration.Tests;

public class Invitation_Events_AreAppendedWithoutSecrets : IAsyncLifetime
{
    private readonly IdentityTestHost _host = new();

    public Task InitializeAsync() => _host.InitializeAsync();

    public Task DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task Invitation_Events_AreAppendedWithoutSecrets_OnInviteLifecycle()
    {
        var ownerClient = _host.CreateClient();
        var created = await IdentityApi.CreateOrganizationAsync(ownerClient, "Boreas", "Ada", "ada@example.com", "password1");
        var ownerSession = await created.Content.ReadFromJsonAsync<SessionBody>();
        IdentityTestHost.UseBearer(ownerClient, ownerSession!.AccessToken);

        var invite = await ownerClient.PostAsJsonAsync("/invitations", new { email = "can@example.com", role = "Sales" });
        var inviteBody = await invite.Content.ReadFromJsonAsync<CreatedInviteBody>();
        var guest = _host.CreateClient();
        await guest.PostAsJsonAsync($"{IdentityTestHost.InvitePath(inviteBody!.Token)}/accept", new { name = "Can", password = "password1" });

        var listed = await ownerClient.GetFromJsonAsync<MembersBody>("/members");
        var salesId = listed!.Members.Single(member => member.Email == "can@example.com").Id;
        await ownerClient.PostAsJsonAsync($"/members/{salesId}/role", new { role = "Viewer" });

        var pending = await ownerClient.PostAsJsonAsync("/invitations", new { email = "efe@example.com", role = "Finance" });
        var pendingBody = await pending.Content.ReadFromJsonAsync<CreatedInviteBody>();
        await ownerClient.PostAsync($"/invitations/{pendingBody!.Id}/revoke", content: null);

        var salesSignIn = await guest.PostAsJsonAsync("/session", new { email = "can@example.com", password = "password1" });
        var salesSession = await salesSignIn.Content.ReadFromJsonAsync<SessionBody>();
        IdentityTestHost.UseBearer(guest, salesSession!.AccessToken);
        await guest.GetAsync("/members");
        var refusedPreview = await ownerClient.GetAsync("/invites/not-a-real-token");
        Assert.Equal(System.Net.HttpStatusCode.NotFound, refusedPreview.StatusCode);
        var refusedAccept = await guest.PostAsJsonAsync("/invites/not-a-real-token/accept", new { name = "Can", password = "password1" });
        Assert.Equal(System.Net.HttpStatusCode.NotFound, refusedAccept.StatusCode);

        await using var connection = new NpgsqlConnection(_host.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """select "EventType", "Actor", "Detail" from event_log""",
            connection);
        await using var reader = await command.ExecuteReaderAsync();
        var types = new List<string>();
        while (await reader.ReadAsync())
        {
            types.Add(reader.GetString(0));
            var actor = reader.GetString(1);
            var detail = reader.GetString(2);
            Assert.DoesNotContain("password1", actor, StringComparison.Ordinal);
            Assert.DoesNotContain("password1", detail, StringComparison.Ordinal);
            Assert.DoesNotContain(inviteBody.Token, actor, StringComparison.Ordinal);
            Assert.DoesNotContain(inviteBody.Token, detail, StringComparison.Ordinal);
            Assert.DoesNotContain(pendingBody.Token, detail, StringComparison.Ordinal);
        }

        Assert.Contains("InvitationCreated", types);
        Assert.Contains("InvitationAccepted", types);
        Assert.Contains("InvitationRevoked", types);
        Assert.Contains("MemberRoleChanged", types);
        Assert.Contains("AuthorizationViolation", types);
        Assert.Contains("InvitationActionRefused", types);
    }
}
