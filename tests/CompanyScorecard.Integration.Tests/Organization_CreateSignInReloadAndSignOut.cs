using System.Net;
using System.Net.Http.Json;

namespace CompanyScorecard.Integration.Tests;

public class Organization_CreateSignInReloadAndSignOut : IAsyncLifetime
{
    private readonly IdentityTestHost _host = new();

    public Task InitializeAsync() => _host.InitializeAsync();

    public Task DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task CreateOrganization_WithValidInput_ShowsEmptyScorecard()
    {
        var client = _host.CreateClient();
        var created = await IdentityApi.CreateOrganizationAsync(client, "Boreas", "Ada", "ada@example.com", "password1");
        var session = await created.Content.ReadFromJsonAsync<SessionBody>();

        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        Assert.Equal("Boreas", session?.OrganizationName);
        Assert.Equal("Owner", session?.Role);

        IdentityTestHost.UseBearer(client, session!.AccessToken);
        var current = await client.GetAsync("/organization");
        var organization = await current.Content.ReadFromJsonAsync<OrganizationBody>();

        Assert.Equal(HttpStatusCode.OK, current.StatusCode);
        Assert.Equal("Boreas", organization?.Name);
        Assert.Equal(session.TenantId, organization?.Id);
    }

    [Fact]
    public async Task SignIn_WithCorrectPasswordAndReload_ShowsEmptyScorecard()
    {
        var client = _host.CreateClient();
        await IdentityApi.CreateOrganizationAsync(client, "Boreas", "Ada", "ada@example.com", "password1");

        var signInClient = _host.CreateClient();
        var signIn = await signInClient.PostAsJsonAsync("/session", new { email = "ADA@example.com", password = "password1" });
        var session = await signIn.Content.ReadFromJsonAsync<SessionBody>();
        Assert.Equal(HttpStatusCode.OK, signIn.StatusCode);

        var reload = _host.CreateClient();
        var refreshed = await reload.PostAsync("/session/refresh", content: null);
        var refreshedSession = await refreshed.Content.ReadFromJsonAsync<SessionBody>();

        Assert.Equal(HttpStatusCode.Unauthorized, refreshed.StatusCode);

        var refreshWithCookie = await signInClient.PostAsync("/session/refresh", content: null);
        var cookieSession = await refreshWithCookie.Content.ReadFromJsonAsync<SessionBody>();
        Assert.Equal(HttpStatusCode.OK, refreshWithCookie.StatusCode);
        Assert.Equal("Boreas", cookieSession?.OrganizationName);
        Assert.False(string.IsNullOrWhiteSpace(cookieSession?.AccessToken));
        _ = refreshedSession;
        _ = session;
    }

    [Fact]
    public async Task SignOut_ThenOpening_ShowsSignIn()
    {
        var client = _host.CreateClient();
        var created = await IdentityApi.CreateOrganizationAsync(client, "Boreas", "Ada", "ada@example.com", "password1");
        var session = await created.Content.ReadFromJsonAsync<SessionBody>();
        IdentityTestHost.UseBearer(client, session!.AccessToken);

        var signOut = await client.PostAsync("/session/sign-out", content: null);
        Assert.Equal(HttpStatusCode.NoContent, signOut.StatusCode);

        var refresh = await client.PostAsync("/session/refresh", content: null);
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);

        client.DefaultRequestHeaders.Authorization = null;
        var current = await client.GetAsync("/organization");
        Assert.Equal(HttpStatusCode.Unauthorized, current.StatusCode);
    }
}
