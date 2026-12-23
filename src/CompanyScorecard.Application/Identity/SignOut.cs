namespace CompanyScorecard.Application.Identity;

public sealed class SignOut
{
    private readonly IIdentityStore _store;
    private readonly ITokenIssuer _tokens;

    public SignOut(IIdentityStore store, ITokenIssuer tokens)
    {
        _store = store;
        _tokens = tokens;
    }

    public async Task HandleAsync(string? refreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        await _store.DeleteRefreshTokenAsync(_tokens.HashRefreshToken(refreshToken), cancellationToken);
    }
}
