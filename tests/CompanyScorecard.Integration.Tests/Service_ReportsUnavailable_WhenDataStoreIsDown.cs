using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CompanyScorecard.Integration.Tests;

public class AvailabilityWhenDataStoreIsDownTests
{
    [Fact]
    public async Task Service_ReportsUnavailable_WhenDataStoreIsDown()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting(
                "ConnectionStrings:Scorecard",
                "Host=127.0.0.1;Port=1;Database=scorecard;Username=scorecard;Password=scorecard;Timeout=1");
            builder.UseSetting("Jwt:SigningKey", "test-only-scorecard-jwt-signing-key-32");
        });

        var client = factory.CreateClient();
        var response = await client.GetAsync("/availability");
        var body = await response.Content.ReadFromJsonAsync<AvailabilityBody>();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("unavailable", body?.Status);
    }

    private sealed record AvailabilityBody([property: JsonPropertyName("status")] string Status);
}
