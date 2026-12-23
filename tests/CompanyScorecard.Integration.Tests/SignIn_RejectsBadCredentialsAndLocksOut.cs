using System.Net;
using System.Net.Http.Json;

namespace CompanyScorecard.Integration.Tests;

public class SignIn_RejectsBadCredentialsAndLocksOut : IAsyncLifetime
{
    private readonly IdentityTestHost _host = new();

    public Task InitializeAsync() => _host.InitializeAsync();

    public Task DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task SignIn_RejectsBadCredentialsAndLocksOut_AfterFiveFailures()
    {
        var client = _host.CreateClient();
        await IdentityApi.CreateOrganizationAsync(client, "Boreas", "Ada", "ada@example.com", "password1");

        var empty = await client.PostAsJsonAsync("/session", new { email = "", password = "" });
        var emptyBody = await empty.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, empty.StatusCode);

        string? failedBody = null;
        for (var i = 0; i < 5; i++)
        {
            var failed = await client.PostAsJsonAsync("/session", new { email = "ada@example.com", password = "wrong-password" });
            var body = await failed.Content.ReadAsStringAsync();
            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
            failedBody ??= body;
            Assert.Equal(failedBody, body);
        }

        var locked = await client.PostAsJsonAsync("/session", new { email = "ada@example.com", password = "password1" });
        var lockedBody = await locked.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, locked.StatusCode);
        Assert.Equal(emptyBody, failedBody);
        Assert.Equal(emptyBody, lockedBody);
        Assert.DoesNotContain("ada@example.com", emptyBody, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("password", emptyBody, StringComparison.OrdinalIgnoreCase);

        var unknown = _host.CreateClient();
        string? unknownBody = null;
        for (var i = 0; i < 5; i++)
        {
            var failed = await unknown.PostAsJsonAsync("/session", new { email = "nobody@example.com", password = "wrong-password" });
            var body = await failed.Content.ReadAsStringAsync();
            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
            unknownBody ??= body;
            Assert.Equal(unknownBody, body);
        }

        var unknownLocked = await unknown.PostAsJsonAsync("/session", new { email = "nobody@example.com", password = "password1" });
        var unknownLockedBody = await unknownLocked.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, unknownLocked.StatusCode);
        Assert.Equal(emptyBody, unknownBody);
        Assert.Equal(emptyBody, unknownLockedBody);
    }
}
