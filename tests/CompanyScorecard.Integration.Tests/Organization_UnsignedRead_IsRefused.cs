using System.Net;
using System.Net.Http.Json;

namespace CompanyScorecard.Integration.Tests;

public class Organization_UnsignedRead_IsRefused : IAsyncLifetime
{
    private readonly IdentityTestHost _host = new();

    public Task InitializeAsync() => _host.InitializeAsync();

    public Task DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task Organization_UnsignedRead_IsRefused_WithoutOrganizationData()
    {
        var client = _host.CreateClient();
        var created = await IdentityApi.CreateOrganizationAsync(client, "Boreas", "Ada", "ada@example.com", "password1");
        var session = await created.Content.ReadFromJsonAsync<SessionBody>();

        var unsigned = _host.CreateClient();
        var current = await unsigned.GetAsync("/organization");
        var byId = await unsigned.GetAsync($"/organizations/{session!.TenantId}");
        var body = await current.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, current.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, byId.StatusCode);
        Assert.DoesNotContain("Boreas", body, StringComparison.Ordinal);
    }
}
