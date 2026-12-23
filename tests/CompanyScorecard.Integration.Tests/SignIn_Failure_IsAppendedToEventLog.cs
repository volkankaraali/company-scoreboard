using System.Net.Http.Json;
using Npgsql;

namespace CompanyScorecard.Integration.Tests;

public class SignIn_Failure_IsAppendedToEventLog : IAsyncLifetime
{
    private readonly IdentityTestHost _host = new();

    public Task InitializeAsync() => _host.InitializeAsync();

    public Task DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task SignIn_Failure_IsAppendedToEventLog_WithoutPassword()
    {
        var client = _host.CreateClient();
        await IdentityApi.CreateOrganizationAsync(client, "Boreas", "Ada", "ada@example.com", "password1");
        await client.PostAsJsonAsync("/session", new { email = "ada@example.com", password = "wrong-password" });

        await using var connection = new NpgsqlConnection(_host.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """select "Actor", "Detail" from event_log where "EventType" = 'SignInFailed'""",
            connection);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        var actor = reader.GetString(0);
        var detail = reader.GetString(1);
        Assert.Equal("ada@example.com", actor);
        Assert.DoesNotContain("wrong-password", detail, StringComparison.Ordinal);
        Assert.DoesNotContain("password1", detail, StringComparison.Ordinal);
        Assert.DoesNotContain("wrong-password", actor, StringComparison.Ordinal);
    }
}
