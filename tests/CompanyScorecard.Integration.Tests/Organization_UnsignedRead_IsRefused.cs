using System.Net;
using System.Net.Http.Json;
using Npgsql;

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

        await using var connection = new NpgsqlConnection(_host.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """select "Actor", "Detail" from event_log where "EventType" = 'AuthorizationViolation'""",
            connection);
        await using var reader = await command.ExecuteReaderAsync();
        var rows = 0;
        while (await reader.ReadAsync())
        {
            rows++;
            Assert.Equal("anonymous", reader.GetString(0));
            Assert.DoesNotContain("Boreas", reader.GetString(1), StringComparison.Ordinal);
        }

        Assert.Equal(2, rows);
    }
}
