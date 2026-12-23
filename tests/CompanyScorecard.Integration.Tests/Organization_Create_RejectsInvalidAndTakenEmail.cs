using System.Net;
using Npgsql;

namespace CompanyScorecard.Integration.Tests;

public class Organization_Create_RejectsInvalidAndTakenEmail : IAsyncLifetime
{
    private readonly IdentityTestHost _host = new();

    public Task InitializeAsync() => _host.InitializeAsync();

    public Task DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task Organization_Create_RejectsInvalidAndTakenEmail_WithoutCreatingASecondAccount()
    {
        var client = _host.CreateClient();

        var empty = await IdentityApi.CreateOrganizationAsync(client, " ", "Ada", "ada@example.com", "password1");
        var shortPassword = await IdentityApi.CreateOrganizationAsync(client, "Boreas", "Ada", "ada@example.com", "short");
        var badEmail = await IdentityApi.CreateOrganizationAsync(client, "Boreas", "Ada", "not-an-email", "password1");
        var emptyBody = await empty.Content.ReadAsStringAsync();
        var shortBody = await shortPassword.Content.ReadAsStringAsync();
        var badEmailBody = await badEmail.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, shortPassword.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badEmail.StatusCode);
        Assert.Equal(emptyBody, shortBody);
        Assert.Equal(emptyBody, badEmailBody);

        await AssertRowCountAsync("users", 0);
        await AssertRowCountAsync("organizations", 0);

        var first = await IdentityApi.CreateOrganizationAsync(client, "Boreas", "Ada", "ada@example.com", "password1");
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        var taken = await IdentityApi.CreateOrganizationAsync(client, "Other", "Bob", "ADA@example.com", "password1");
        Assert.Equal(HttpStatusCode.Conflict, taken.StatusCode);
        await AssertRowCountAsync("users", 1);
        await AssertRowCountAsync("organizations", 1);

        var concurrent = _host.CreateClient();
        var firstRace = IdentityApi.CreateOrganizationAsync(client, "RaceA", "Ann", "race@example.com", "password1");
        var secondRace = IdentityApi.CreateOrganizationAsync(concurrent, "RaceB", "Bea", "race@example.com", "password1");
        var results = await Task.WhenAll(firstRace, secondRace);
        Assert.Contains(results, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Contains(results, response => response.StatusCode == HttpStatusCode.Conflict);
    }

    private async Task AssertRowCountAsync(string table, int expected)
    {
        await using var connection = new NpgsqlConnection(_host.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"""select count(*) from {table}""", connection);
        var count = (long)(await command.ExecuteScalarAsync() ?? 0L);
        Assert.Equal(expected, count);
    }
}
