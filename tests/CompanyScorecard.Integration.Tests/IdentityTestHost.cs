using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace CompanyScorecard.Integration.Tests;

internal sealed class IdentityTestHost : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18")
        .WithDatabase("scorecard")
        .WithUsername("scorecard")
        .WithPassword("scorecard")
        .Build();

    public WebApplicationFactory<Program> Factory { get; private set; } = null!;
    public string ConnectionString => _postgres.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:Scorecard", ConnectionString);
            builder.UseSetting("Jwt:SigningKey", "test-only-scorecard-jwt-signing-key-32");
        });
    }

    public async Task DisposeAsync()
    {
        await Factory.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    public HttpClient CreateClient() => Factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        HandleCookies = true,
    });

    public static void UseBearer(HttpClient client, string accessToken) =>
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

    public static string InvitePath(string token) => $"/invites/{Uri.EscapeDataString(token)}";
}

internal sealed record SessionBody(
    [property: JsonPropertyName("accessToken")] string AccessToken,
    [property: JsonPropertyName("organizationName")] string OrganizationName,
    [property: JsonPropertyName("tenantId")] Guid TenantId,
    [property: JsonPropertyName("role")] string Role);

internal sealed record OrganizationBody(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("name")] string Name);

internal static class IdentityApi
{
    public static Task<HttpResponseMessage> CreateOrganizationAsync(
        HttpClient client,
        string organizationName,
        string personName,
        string email,
        string password) =>
        client.PostAsJsonAsync("/organizations", new
        {
            organizationName,
            personName,
            email,
            password,
        });
}
