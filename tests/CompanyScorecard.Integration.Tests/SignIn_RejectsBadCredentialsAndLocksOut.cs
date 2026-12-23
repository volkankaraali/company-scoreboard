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
        Assert.Equal(HttpStatusCode.Unauthorized, empty.StatusCode);

        for (var i = 0; i < 5; i++)
        {
            var failed = await client.PostAsJsonAsync("/session", new { email = "ada@example.com", password = "wrong-password" });
            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
        }

        var locked = await client.PostAsJsonAsync("/session", new { email = "ada@example.com", password = "password1" });
        Assert.Equal(HttpStatusCode.Unauthorized, locked.StatusCode);
    }
}
