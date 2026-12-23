using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace CompanyScorecard.Integration.Tests;

public class AvailabilityWhenDataStoreIsUpTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18")
        .WithDatabase("scorecard")
        .WithUsername("scorecard")
        .WithPassword("scorecard")
        .Build();

    public async Task InitializeAsync() => await _postgres.StartAsync();

    public async Task DisposeAsync() => await _postgres.DisposeAsync();

    [Fact]
    public async Task Service_ReportsAvailable_WhenDataStoreIsUp()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:Scorecard", _postgres.GetConnectionString());
            builder.UseSetting("Jwt:SigningKey", "test-only-scorecard-jwt-signing-key-32");
        });

        var client = factory.CreateClient();
        var response = await client.GetAsync("/availability");
        var body = await response.Content.ReadFromJsonAsync<AvailabilityBody>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("available", body?.Status);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());
        Assert.Contains("frame-ancestors 'none'", response.Headers.GetValues("Content-Security-Policy").Single(), StringComparison.Ordinal);
    }

    private sealed record AvailabilityBody([property: JsonPropertyName("status")] string Status);
}
