namespace CompanyScorecard.Application;

public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);

public interface ITokenIssuer
{
    AccessToken IssueAccessToken(Guid userId, Guid tenantId, string role);
    string CreateRefreshToken();
    string HashRefreshToken(string refreshToken);
}
