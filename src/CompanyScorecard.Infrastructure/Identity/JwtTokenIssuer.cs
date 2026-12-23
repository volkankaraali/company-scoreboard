using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using CompanyScorecard.Application;
using Microsoft.IdentityModel.Tokens;

namespace CompanyScorecard.Infrastructure.Identity;

public sealed class JwtTokenIssuer : ITokenIssuer
{
    public const string TenantClaim = "tenant_id";
    private readonly SymmetricSecurityKey _key;
    private readonly IClock _clock;

    public JwtTokenIssuer(string signingKey, IClock clock)
    {
        _key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey));
        _clock = clock;
    }

    public AccessToken IssueAccessToken(Guid userId, Guid tenantId, string role)
    {
        var expires = _clock.UtcNow.AddMinutes(15);
        var credentials = new SigningCredentials(_key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new Claim(TenantClaim, tenantId.ToString()),
                new Claim(ClaimTypes.Role, role),
            ],
            expires: expires.UtcDateTime,
            signingCredentials: credentials);
        return new AccessToken(new JwtSecurityTokenHandler().WriteToken(token), expires);
    }

    public string CreateRefreshToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    public string HashRefreshToken(string refreshToken)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken));
        return Convert.ToHexString(bytes);
    }
}
