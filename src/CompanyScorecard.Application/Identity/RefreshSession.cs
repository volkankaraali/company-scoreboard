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
        return IdentityResult<SessionTokens>.Ok(
            await SessionIssuer.IssueAsync(_store, _tokens, _clock, user, organization, cancellationToken));
    }
}
