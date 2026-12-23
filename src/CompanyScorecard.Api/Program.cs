using System.Text;
using CompanyScorecard.Api;
using CompanyScorecard.Application;
using CompanyScorecard.Application.Identity;
using CompanyScorecard.Domain;
using CompanyScorecard.Infrastructure;
using CompanyScorecard.Infrastructure.Identity;
using CompanyScorecard.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Scorecard") ?? string.Empty;
var signingKey = builder.Configuration["Jwt:SigningKey"] ?? string.Empty;
if (Encoding.UTF8.GetByteCount(signingKey) < 32)
{
    throw new InvalidOperationException("Jwt:SigningKey must be at least 32 bytes.");
}

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenantContext, HttpTenantContext>();
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddSingleton<IPasswordHasher, AspNetPasswordHasher>();
builder.Services.AddSingleton<ITokenIssuer>(sp => new JwtTokenIssuer(signingKey, sp.GetRequiredService<IClock>()));
builder.Services.AddSingleton<IAvailabilityProbe>(new PostgresAvailability(connectionString));
builder.Services.AddDbContext<ScorecardDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<IIdentityStore, EfIdentityStore>();
builder.Services.AddScoped<CreateOrganization>();
builder.Services.AddScoped<SignIn>();
builder.Services.AddScoped<SignOut>();
builder.Services.AddScoped<RefreshSession>();
builder.Services.AddScoped<GetCurrentOrganization>();
builder.Services.AddScoped<GetOrganization>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins("http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials());
});

var app = builder.Build();
app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        var headers = context.Response.Headers;
        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Referrer-Policy"] = "no-referrer";
        headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
        return Task.CompletedTask;
    });
    await next();
});
app.Use(async (context, next) =>
{
    await next();
    var path = context.Request.Path;
    var organizationRead = path.StartsWithSegments("/organization") || path.StartsWithSegments("/organizations");
    if (!organizationRead)
    {
        return;
    }

    if (context.Response.StatusCode is not (StatusCodes.Status401Unauthorized or StatusCodes.Status404NotFound))
    {
        return;
    }

    var store = context.RequestServices.GetRequiredService<IIdentityStore>();
    var clock = context.RequestServices.GetRequiredService<IClock>();
    var actor = context.User.Identity?.IsAuthenticated == true ? "authenticated" : "anonymous";
    await store.AppendEventAsync(
        EventLogEntry.AuthorizationViolation(Guid.NewGuid(), actor, clock.UtcNow),
        context.RequestAborted);
});
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

using (var scope = app.Services.CreateScope())
{
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<ScorecardDbContext>();
        db.Database.Migrate();
    }
    catch (Exception)
    {
        // Availability still reports closed if PostgreSQL is unreachable.
    }
}

app.MapGet("/availability", async (IAvailabilityProbe probe, CancellationToken cancellationToken) =>
{
    var result = await probe.CheckAsync(cancellationToken);
    return result.IsAvailable
        ? Results.Json(new { status = "available" })
        : Results.Json(new { status = "unavailable" }, statusCode: StatusCodes.Status503ServiceUnavailable);
});

app.MapPost("/organizations", async (CreateOrganizationCommand command, CreateOrganization handler, HttpContext http, CancellationToken cancellationToken) =>
{
    var result = await handler.HandleAsync(command, cancellationToken);
    return ToSessionResult(result, http);
});

app.MapPost("/session", async (SignInCommand command, SignIn handler, HttpContext http, CancellationToken cancellationToken) =>
{
    var result = await handler.HandleAsync(command, cancellationToken);
    return ToSessionResult(result, http);
});

app.MapPost("/session/refresh", async (RefreshSession handler, HttpContext http, CancellationToken cancellationToken) =>
{
    var refresh = http.Request.Cookies["refresh_token"];
    var result = await handler.HandleAsync(refresh, cancellationToken);
    return ToSessionResult(result, http);
});

app.MapPost("/session/sign-out", async (SignOut handler, HttpContext http, CancellationToken cancellationToken) =>
{
    await handler.HandleAsync(http.Request.Cookies["refresh_token"], cancellationToken);
    http.Response.Cookies.Delete("refresh_token");
    return Results.NoContent();
});

app.MapGet("/organization", async (GetCurrentOrganization handler, CancellationToken cancellationToken) =>
{
    var result = await handler.HandleAsync(cancellationToken);
    return ToOrganizationResult(result);
}).RequireAuthorization();

app.MapGet("/organizations/{id:guid}", async (Guid id, GetOrganization handler, CancellationToken cancellationToken) =>
{
    var result = await handler.HandleAsync(id, cancellationToken);
    return ToOrganizationResult(result);
}).RequireAuthorization();

app.Run();

static IResult ToSessionResult(IdentityResult<SessionTokens> result, HttpContext http)
{
    if (result.Outcome == IdentityOutcome.Success && result.Value is { } session)
    {
        http.Response.Cookies.Append("refresh_token", session.RefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = http.Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            Path = "/",
        });
        return Results.Json(new
        {
            accessToken = session.AccessToken,
            organizationName = session.OrganizationName,
            tenantId = session.TenantId,
        });
    }

    return result.Outcome switch
    {
        IdentityOutcome.InvalidInput => Results.Json(new { error = "invalid" }, statusCode: StatusCodes.Status400BadRequest),
        IdentityOutcome.EmailTaken => Results.Json(new { error = "emailTaken" }, statusCode: StatusCodes.Status409Conflict),
        _ => Results.Json(new { error = "signInFailed" }, statusCode: StatusCodes.Status401Unauthorized),
    };
}

static IResult ToOrganizationResult(IdentityResult<OrganizationView> result) =>
    result.Outcome switch
    {
        IdentityOutcome.Success when result.Value is { } organization =>
            Results.Json(new { id = organization.Id, name = organization.Name }),
        IdentityOutcome.MissingTenant => Results.Json(new { error = "unauthorized" }, statusCode: StatusCodes.Status401Unauthorized),
        _ => Results.Json(new { error = "notFound" }, statusCode: StatusCodes.Status404NotFound),
    };

public partial class Program;
