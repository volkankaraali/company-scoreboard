using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace CompanyScorecard.Integration.Tests;

public class Invitation_OwnerCreatesAndInviteeJoins : IAsyncLifetime
{
    private readonly IdentityTestHost _host = new();

    public Task InitializeAsync() => _host.InitializeAsync();

    public Task DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task Invitation_OwnerCreatesAndInviteeJoins_WithAssignedRole()
    {
        var ownerClient = _host.CreateClient();
        var created = await IdentityApi.CreateOrganizationAsync(ownerClient, "Boreas", "Ada", "ada@example.com", "password1");
        var ownerSession = await created.Content.ReadFromJsonAsync<SessionBody>();
        IdentityTestHost.UseBearer(ownerClient, ownerSession!.AccessToken);

        var invite = await ownerClient.PostAsJsonAsync("/invitations", new { email = "can@example.com", role = "Sales" });
        var inviteBody = await invite.Content.ReadFromJsonAsync<CreatedInviteBody>();
        Assert.Equal(HttpStatusCode.OK, invite.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(inviteBody?.Token));

        var laterInvite = await ownerClient.PostAsJsonAsync("/invitations", new { email = "deniz@example.com", role = "Finance" });
        Assert.Equal(HttpStatusCode.OK, laterInvite.StatusCode);
        var members = await ownerClient.GetFromJsonAsync<MembersBody>("/members");
        Assert.Contains(members!.PendingInvitations, row => row.Email == "can@example.com" && row.Token == inviteBody!.Token);
        Assert.Equal("Ada", members.Members[0].Name);
        Assert.Equal("Owner", members.Members[0].Role);
        Assert.Equal(new[] { "can@example.com", "deniz@example.com" }, members.PendingInvitations.Select(row => row.Email).ToArray());

        var previewClient = _host.CreateClient();
        var preview = await previewClient.GetAsync(IdentityTestHost.InvitePath(inviteBody!.Token));
        var previewBody = await preview.Content.ReadFromJsonAsync<InvitePreviewBody>();
        Assert.Equal(HttpStatusCode.OK, preview.StatusCode);
        Assert.Equal("Boreas", previewBody?.OrganizationName);
        Assert.Equal("can@example.com", previewBody?.Email);
        Assert.Equal("Sales", previewBody?.Role);

        var accept = await previewClient.PostAsJsonAsync($"{IdentityTestHost.InvitePath(inviteBody.Token)}/accept", new { name = "Can", password = "password1" });
        var salesSession = await accept.Content.ReadFromJsonAsync<SessionBody>();
        Assert.Equal(HttpStatusCode.OK, accept.StatusCode);
        Assert.Equal("Sales", salesSession?.Role);
        Assert.Equal("Boreas", salesSession?.OrganizationName);

        IdentityTestHost.UseBearer(previewClient, salesSession!.AccessToken);
        var membersAsSales = await previewClient.GetAsync("/members");
        Assert.Equal(HttpStatusCode.NotFound, membersAsSales.StatusCode);

        var reload = await previewClient.PostAsync("/session/refresh", content: null);
        var reloaded = await reload.Content.ReadFromJsonAsync<SessionBody>();
        Assert.Equal(HttpStatusCode.OK, reload.StatusCode);
        Assert.Equal("Sales", reloaded?.Role);
        var salesOrg = await previewClient.GetFromJsonAsync<OrganizationBody>("/organization");
        Assert.Equal("Boreas", salesOrg?.Name);
        var salesSignOut = await previewClient.PostAsync("/session/sign-out", content: null);
        Assert.Equal(HttpStatusCode.NoContent, salesSignOut.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await previewClient.PostAsync("/session/refresh", content: null)).StatusCode);

        var salesSignIn = _host.CreateClient();
        var salesSignedIn = await salesSignIn.PostAsJsonAsync("/session", new { email = "can@example.com", password = "password1" });
        var salesSignedInSession = await salesSignedIn.Content.ReadFromJsonAsync<SessionBody>();
        Assert.Equal(HttpStatusCode.OK, salesSignedIn.StatusCode);
        Assert.Equal("Sales", salesSignedInSession?.Role);

        var secondAccept = await previewClient.PostAsJsonAsync($"{IdentityTestHost.InvitePath(inviteBody.Token)}/accept", new { name = "Can", password = "password1" });
        Assert.Equal(HttpStatusCode.NotFound, secondAccept.StatusCode);

        await InviteJoinSignInReloadAndSignOutAsync(ownerClient, "zeynep@example.com", "Zeynep", "Owner");
        await InviteJoinSignInReloadAndSignOutAsync(ownerClient, "beste@example.com", "Beste", "Finance");
        await InviteJoinSignInReloadAndSignOutAsync(ownerClient, "izleyici@example.com", "Ipek", "Viewer");
        var ordered = await ownerClient.GetFromJsonAsync<MembersBody>("/members");
        Assert.Equal(new[] { "Ada", "Zeynep", "Beste", "Can", "Ipek" }, ordered!.Members.Select(member => member.Name).ToArray());
        Assert.Equal(new[] { "Owner", "Owner", "Finance", "Sales", "Viewer" }, ordered.Members.Select(member => member.Role).ToArray());

        var taken = await ownerClient.PostAsJsonAsync("/invitations", new { email = "can@example.com", role = "Viewer" });
        Assert.Equal(HttpStatusCode.Conflict, taken.StatusCode);
        var pendingTaken = await ownerClient.PostAsJsonAsync("/invitations", new { email = "new@example.com", role = "Finance" });
        Assert.Equal(HttpStatusCode.OK, pendingTaken.StatusCode);
        var duplicatePending = await ownerClient.PostAsJsonAsync("/invitations", new { email = "NEW@example.com", role = "Viewer" });
        Assert.Equal(HttpStatusCode.Conflict, duplicatePending.StatusCode);

        var invalidInvite = await ownerClient.PostAsJsonAsync("/invitations", new { email = "not-an-email", role = "Sales" });
        Assert.Equal(HttpStatusCode.BadRequest, invalidInvite.StatusCode);
        var invalidAccept = await previewClient.PostAsJsonAsync("/invites/missing-token/accept", new { name = "", password = "short" });
        Assert.Equal(HttpStatusCode.BadRequest, invalidAccept.StatusCode);

        var other = _host.CreateClient();
        await IdentityApi.CreateOrganizationAsync(other, "Notus", "Bea", "bea@example.com", "password1");
        var otherEmail = await ownerClient.PostAsJsonAsync("/invitations", new { email = "bea@example.com", role = "Viewer" });
        Assert.Equal(HttpStatusCode.Conflict, otherEmail.StatusCode);

        var clients = Enumerable.Range(0, 2).Select(_ => _host.CreateClient()).ToArray();
        var concurrentInvite = await ownerClient.PostAsJsonAsync("/invitations", new { email = " concurrent@example.com ".Trim(), role = "Viewer" });
        _ = concurrentInvite;
        var viewerInvite = await ownerClient.PostAsJsonAsync("/invitations", new { email = "izle@example.com", role = "Viewer" });
        var viewerBody = await viewerInvite.Content.ReadFromJsonAsync<CreatedInviteBody>();
        var first = clients[0].PostAsJsonAsync($"{IdentityTestHost.InvitePath(viewerBody!.Token)}/accept", new { name = "Ipek", password = "password1" });
        var second = clients[1].PostAsJsonAsync($"{IdentityTestHost.InvitePath(viewerBody.Token)}/accept", new { name = "Ipek", password = "password1" });
        var results = await Task.WhenAll(first, second);
        Assert.Equal(1, results.Count(response => response.StatusCode == HttpStatusCode.OK));
        Assert.Equal(1, results.Count(response => response.StatusCode == HttpStatusCode.NotFound));
    }

    private async Task InviteJoinSignInReloadAndSignOutAsync(HttpClient ownerClient, string email, string name, string role)
    {
        var invite = await ownerClient.PostAsJsonAsync("/invitations", new { email, role });
        var inviteBody = await invite.Content.ReadFromJsonAsync<CreatedInviteBody>();
        Assert.Equal(HttpStatusCode.OK, invite.StatusCode);
        var guest = _host.CreateClient();
        var accepted = await guest.PostAsJsonAsync($"{IdentityTestHost.InvitePath(inviteBody!.Token)}/accept", new { name, password = "password1" });
        var acceptedSession = await accepted.Content.ReadFromJsonAsync<SessionBody>();
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        Assert.Equal(role, acceptedSession?.Role);

        var signInClient = _host.CreateClient();
        var signIn = await signInClient.PostAsJsonAsync("/session", new { email, password = "password1" });
        var session = await signIn.Content.ReadFromJsonAsync<SessionBody>();
        Assert.Equal(HttpStatusCode.OK, signIn.StatusCode);
        Assert.Equal(role, session?.Role);
        IdentityTestHost.UseBearer(signInClient, session!.AccessToken);
        var organization = await signInClient.GetFromJsonAsync<OrganizationBody>("/organization");
        Assert.Equal("Boreas", organization?.Name);
        var reload = await signInClient.PostAsync("/session/refresh", content: null);
        var reloaded = await reload.Content.ReadFromJsonAsync<SessionBody>();
        Assert.Equal(HttpStatusCode.OK, reload.StatusCode);
        Assert.Equal(role, reloaded?.Role);
        IdentityTestHost.UseBearer(signInClient, reloaded!.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await signInClient.GetAsync("/organization")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await signInClient.PostAsync("/session/sign-out", content: null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await signInClient.PostAsync("/session/refresh", content: null)).StatusCode);
    }

    [Fact]
    public async Task Invitation_ConcurrentCreatesForSameEmail_ReturnEmailTakenWithoutServerError()
    {
        var ownerClient = _host.CreateClient();
        var created = await IdentityApi.CreateOrganizationAsync(ownerClient, "Boreas", "Ada", "ada@example.com", "password1");
        var ownerSession = await created.Content.ReadFromJsonAsync<SessionBody>();
        IdentityTestHost.UseBearer(ownerClient, ownerSession!.AccessToken);
        var secondOwner = _host.CreateClient();
        IdentityTestHost.UseBearer(secondOwner, ownerSession.AccessToken);

        var first = ownerClient.PostAsJsonAsync("/invitations", new { email = "race@example.com", role = "Sales" });
        var second = secondOwner.PostAsJsonAsync("/invitations", new { email = "race@example.com", role = "Viewer" });
        var results = await Task.WhenAll(first, second);

        Assert.Equal(1, results.Count(response => response.StatusCode == HttpStatusCode.OK));
        Assert.Equal(1, results.Count(response => response.StatusCode == HttpStatusCode.Conflict));
        var conflict = results.Single(response => response.StatusCode == HttpStatusCode.Conflict);
        var conflictBody = await conflict.Content.ReadAsStringAsync();
        Assert.Contains("emailTaken", conflictBody, StringComparison.Ordinal);
        Assert.DoesNotContain("Exception", conflictBody, StringComparison.OrdinalIgnoreCase);
        var members = await ownerClient.GetFromJsonAsync<MembersBody>("/members");
        Assert.Equal(1, members!.PendingInvitations.Count(invite => invite.Email == "race@example.com"));
        Assert.DoesNotContain(members.Members, member => member.Email == "race@example.com");
    }
}

internal sealed record CreatedInviteBody(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("email")] string Email,
    [property: JsonPropertyName("role")] string Role,
    [property: JsonPropertyName("token")] string Token);

internal sealed record InvitePreviewBody(
    [property: JsonPropertyName("organizationName")] string OrganizationName,
    [property: JsonPropertyName("email")] string Email,
    [property: JsonPropertyName("role")] string Role);

internal sealed record MembersBody(
    [property: JsonPropertyName("members")] MemberBody[] Members,
    [property: JsonPropertyName("pendingInvitations")] PendingInviteBody[] PendingInvitations);

internal sealed record MemberBody(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("email")] string Email,
    [property: JsonPropertyName("role")] string Role);

internal sealed record PendingInviteBody(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("email")] string Email,
    [property: JsonPropertyName("role")] string Role,
    [property: JsonPropertyName("token")] string Token);
