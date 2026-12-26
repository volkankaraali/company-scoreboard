using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using CompanyScorecard.Application;
using CompanyScorecard.Infrastructure.Identity;

namespace CompanyScorecard.Api;

public sealed class HttpTenantContext : ITenantContext
{
    private readonly IHttpContextAccessor _http;

    public HttpTenantContext(IHttpContextAccessor http)
    {
        _http = http;
    }

    public bool HasTenant => TryRead(out _, out _);

    public Guid TenantId => TryRead(out _, out var tenantId) ? tenantId : Guid.Empty;

    public Guid UserId => TryRead(out var userId, out _) ? userId : Guid.Empty;

    public string Role => TryRead(out _, out _) ? ReadRole() : string.Empty;

    private bool TryRead(out Guid userId, out Guid tenantId)
    {
        userId = Guid.Empty;
        tenantId = Guid.Empty;
        var user = _http.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
        {
            return false;
        }

        var subject = user.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? user.FindFirstValue(ClaimTypes.NameIdentifier);
        var tenant = user.FindFirstValue(JwtTokenIssuer.TenantClaim);
        return Guid.TryParse(subject, out userId) && Guid.TryParse(tenant, out tenantId);
    }

    private string ReadRole() =>
        _http.HttpContext?.User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
}
