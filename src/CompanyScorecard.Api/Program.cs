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
builder.Services.AddScoped<CreateInvitation>();
builder.Services.AddScoped<ListMembers>();
builder.Services.AddScoped<RevokeInvitation>();
builder.Services.AddScoped<ChangeMemberRole>();
builder.Services.AddScoped<GetInvitation>();
builder.Services.AddScoped<AcceptInvitation>();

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
    var protectedRead = path.StartsWithSegments("/organization") ||
        path.StartsWithSegments("/organizations") ||
        path.StartsWithSegments("/members") ||
        path.StartsWithSegments("/invitations");
    if (!protectedRead)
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

app.MapGet("/members", async (ListMembers handler, CancellationToken cancellationToken) =>
{
    var result = await handler.HandleAsync(cancellationToken);
    return ToMembersResult(result);
}).RequireAuthorization();

app.MapPost("/invitations", async (CreateInvitationCommand command, CreateInvitation handler, CancellationToken cancellationToken) =>
{
    var result = await handler.HandleAsync(command, cancellationToken);
    return ToInvitationCreateResult(result);
}).RequireAuthorization();

app.MapPost("/invitations/{id:guid}/revoke", async (Guid id, RevokeInvitation handler, CancellationToken cancellationToken) =>
{
    var result = await handler.HandleAsync(id, cancellationToken);
    return result.Outcome == IdentityOutcome.Success
        ? Results.NoContent()
        : ToForbiddenOrMissing(result.Outcome);
}).RequireAuthorization();

app.MapPost("/members/{id:guid}/role", async (Guid id, ChangeMemberRoleCommand command, ChangeMemberRole handler, CancellationToken cancellationToken) =>
{
    var result = await handler.HandleAsync(command with { MemberId = id }, cancellationToken);
    return ToMemberRoleResult(result);
}).RequireAuthorization();

app.MapGet("/invites/{token}", async (string token, GetInvitation handler, HttpContext http, CancellationToken cancellationToken) =>
{
    var caller = http.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    var result = await handler.HandleAsync(token, caller, cancellationToken);
    return result.Outcome switch
    {
        IdentityOutcome.Success when result.Value is { } preview =>
            Results.Json(new { organizationName = preview.OrganizationName, email = preview.Email, role = preview.Role }),
        IdentityOutcome.RateLimited =>
            Results.Json(new { error = "rateLimited" }, statusCode: StatusCodes.Status429TooManyRequests),
        _ => Results.Json(new { error = "inviteUnavailable" }, statusCode: StatusCodes.Status404NotFound),
    };
});

app.MapPost("/invites/{token}/accept", async (string token, AcceptInvitationCommand command, AcceptInvitation handler, HttpContext http, CancellationToken cancellationToken) =>
{
    var caller = http.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    var result = await handler.HandleAsync(command with { Token = token, CallerKey = caller }, cancellationToken);
    return ToAcceptResult(result, http);
});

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
            role = session.Role,
        });
    }

    return result.Outcome switch
    {
        IdentityOutcome.InvalidInput => Results.Json(new { error = "invalid" }, statusCode: StatusCodes.Status400BadRequest),
        IdentityOutcome.EmailTaken => Results.Json(new { error = "emailTaken" }, statusCode: StatusCodes.Status409Conflict),
        _ => Results.Json(new { error = "signInFailed" }, statusCode: StatusCodes.Status401Unauthorized),
    };
}

static IResult ToAcceptResult(IdentityResult<SessionTokens> result, HttpContext http)
{
    if (result.Outcome == IdentityOutcome.Success)
    {
        return ToSessionResult(result, http);
    }

    return result.Outcome switch
    {
        IdentityOutcome.InvalidInput => Results.Json(new { error = "invalid" }, statusCode: StatusCodes.Status400BadRequest),
        IdentityOutcome.RateLimited => Results.Json(new { error = "rateLimited" }, statusCode: StatusCodes.Status429TooManyRequests),
        _ => Results.Json(new { error = "inviteUnavailable" }, statusCode: StatusCodes.Status404NotFound),
    };
}

static IResult ToMembersResult(IdentityResult<MembersView> result) =>
    result.Outcome == IdentityOutcome.Success && result.Value is { } members
        ? Results.Json(new
        {
            members = members.Members.Select(member => new { id = member.Id, name = member.Name, email = member.Email, role = member.Role }),
            pendingInvitations = members.PendingInvitations.Select(invite => new
            {
                id = invite.Id,
                email = invite.Email,
                role = invite.Role,
                token = invite.TokenSecret,
            }),
        })
        : ToForbiddenOrMissing(result.Outcome);

static IResult ToInvitationCreateResult(IdentityResult<CreatedInvitation> result) =>
    result.Outcome switch
    {
        IdentityOutcome.Success when result.Value is { } created =>
            Results.Json(new { id = created.Id, email = created.Email, role = created.Role, token = created.TokenSecret }),
        IdentityOutcome.InvalidInput => Results.Json(new { error = "invalid" }, statusCode: StatusCodes.Status400BadRequest),
        IdentityOutcome.EmailTaken => Results.Json(new { error = "emailTaken" }, statusCode: StatusCodes.Status409Conflict),
        _ => ToForbiddenOrMissing(result.Outcome),
    };

static IResult ToMemberRoleResult(IdentityResult<MemberView> result) =>
    result.Outcome switch
    {
        IdentityOutcome.Success when result.Value is { } member =>
            Results.Json(new { id = member.Id, name = member.Name, email = member.Email, role = member.Role }),
        IdentityOutcome.InvalidInput => Results.Json(new { error = "invalid" }, statusCode: StatusCodes.Status400BadRequest),
        IdentityOutcome.LastOwner => Results.Json(new { error = "lastOwner" }, statusCode: StatusCodes.Status409Conflict),
        _ => ToForbiddenOrMissing(result.Outcome),
    };

static IResult ToForbiddenOrMissing(IdentityOutcome outcome) =>
    outcome == IdentityOutcome.MissingTenant
        ? Results.Json(new { error = "unauthorized" }, statusCode: StatusCodes.Status401Unauthorized)
        : Results.Json(new { error = "notFound" }, statusCode: StatusCodes.Status404NotFound);

static IResult ToOrganizationResult(IdentityResult<OrganizationView> result) =>
    result.Outcome switch
    {
        IdentityOutcome.Success when result.Value is { } organization =>
            Results.Json(new { id = organization.Id, name = organization.Name }),
        IdentityOutcome.MissingTenant => Results.Json(new { error = "unauthorized" }, statusCode: StatusCodes.Status401Unauthorized),
        _ => Results.Json(new { error = "notFound" }, statusCode: StatusCodes.Status404NotFound),
    };

public partial class Program;
