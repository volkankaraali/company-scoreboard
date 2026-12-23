using System.Net;
using System.Net.Http.Json;
using Npgsql;

namespace CompanyScorecard.Integration.Tests;

public class Organization_OtherTenantRead_Returns404 : IAsyncLifetime
{
    private readonly IdentityTestHost _host = new();

    public Task InitializeAsync() => _host.InitializeAsync();

    public Task DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task Organization_OtherTenantRead_Returns404_WithoutRevealingExistence()
    {
        var clientA = _host.CreateClient();
        var createdA = await IdentityApi.CreateOrganizationAsync(clientA, "Boreas", "Ada", "ada@example.com", "password1");
        var sessionA = await createdA.Content.ReadFromJsonAsync<SessionBody>();

        var clientB = _host.CreateClient();
        var createdB = await IdentityApi.CreateOrganizationAsync(clientB, "Notus", "Bea", "bea@example.com", "password1");
        var sessionB = await createdB.Content.ReadFromJsonAsync<SessionBody>();

        IdentityTestHost.UseBearer(clientA, sessionA!.AccessToken);
        var cross = await clientA.GetAsync($"/organizations/{sessionB!.TenantId}");
        var missing = await clientA.GetAsync($"/organizations/{Guid.NewGuid()}");
        var crossBody = await cross.Content.ReadAsStringAsync();
        var missingBody = await missing.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, cross.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(missingBody, crossBody);
        Assert.DoesNotContain("Notus", crossBody, StringComparison.Ordinal);
        Assert.DoesNotContain(sessionB.TenantId.ToString(), crossBody, StringComparison.OrdinalIgnoreCase);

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
            var detail = reader.GetString(1);
            Assert.Equal("authenticated", reader.GetString(0));
            Assert.DoesNotContain("Notus", detail, StringComparison.Ordinal);
            Assert.DoesNotContain("Boreas", detail, StringComparison.Ordinal);
        }

        Assert.Equal(2, rows);
    }
}
