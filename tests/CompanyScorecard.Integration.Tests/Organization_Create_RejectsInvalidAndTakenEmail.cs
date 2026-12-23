using System.Net;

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
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, shortPassword.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badEmail.StatusCode);

        var first = await IdentityApi.CreateOrganizationAsync(client, "Boreas", "Ada", "ada@example.com", "password1");
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        var taken = await IdentityApi.CreateOrganizationAsync(client, "Other", "Bob", "ADA@example.com", "password1");
        Assert.Equal(HttpStatusCode.Conflict, taken.StatusCode);

        var concurrent = _host.CreateClient();
        var firstRace = IdentityApi.CreateOrganizationAsync(client, "RaceA", "Ann", "race@example.com", "password1");
        var secondRace = IdentityApi.CreateOrganizationAsync(concurrent, "RaceB", "Bea", "race@example.com", "password1");
        var results = await Task.WhenAll(firstRace, secondRace);
        Assert.Contains(results, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Contains(results, response => response.StatusCode == HttpStatusCode.Conflict);
    }
}
