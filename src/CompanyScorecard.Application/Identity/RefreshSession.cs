namespace CompanyScorecard.Application.Identity;

public sealed class RefreshSession
{
    private readonly IIdentityStore _store;
    private readonly ITokenIssuer _tokens;
    private readonly IClock _clock;

    public RefreshSession(IIdentityStore store, ITokenIssuer tokens, IClock clock)
    {
        _store = store;
        _tokens = tokens;
        _clock = clock;
    }

    public async Task<IdentityResult<SessionTokens>> HandleAsync(string? refreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return IdentityResult<SessionTokens>.Fail(IdentityOutcome.Unauthorized);
        }

        var stored = await _store.FindRefreshTokenAsync(_tokens.HashRefreshToken(refreshToken), cancellationToken);
        if (stored is null)
        {
            return IdentityResult<SessionTokens>.Fail(IdentityOutcome.Unauthorized);
        }

        var user = await _store.FindUserByIdAsync(stored.UserId, cancellationToken);
        var organization = await _store.FindOrganizationForSessionAsync(stored.TenantId, cancellationToken);
        if (user is null || organization is null)
        {
            return IdentityResult<SessionTokens>.Fail(IdentityOutcome.Unauthorized);
        }

        await _store.DeleteRefreshTokenAsync(stored.TokenHash, cancellationToken);
        var access = _tokens.IssueAccessToken(user.Id, user.TenantId, user.Role);
        var nextRefresh = _tokens.CreateRefreshToken();
        await _store.SaveRefreshTokenAsync(
            new StoredRefreshToken(user.Id, user.TenantId, _tokens.HashRefreshToken(nextRefresh), _clock.UtcNow),
            cancellationToken);
        return IdentityResult<SessionTokens>.Ok(
            new SessionTokens(access.Value, access.ExpiresAt, nextRefresh, user.Id, user.TenantId, organization.Name));
    }
}
