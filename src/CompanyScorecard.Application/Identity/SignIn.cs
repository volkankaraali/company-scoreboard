using CompanyScorecard.Domain;

namespace CompanyScorecard.Application.Identity;

public sealed record SignInCommand(string? Email, string? Password);

public sealed class SignIn
{
    private readonly IIdentityStore _store;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenIssuer _tokens;
    private readonly IClock _clock;

    public SignIn(IIdentityStore store, IPasswordHasher passwordHasher, ITokenIssuer tokens, IClock clock)
    {
        _store = store;
        _passwordHasher = passwordHasher;
        _tokens = tokens;
        _clock = clock;
    }

    public async Task<IdentityResult<SessionTokens>> HandleAsync(SignInCommand command, CancellationToken cancellationToken)
    {
        if (!EmailAddress.TryCreate(command.Email, out var email) || string.IsNullOrEmpty(command.Password))
        {
            await RecordFailureAsync(command.Email, cancellationToken);
            return IdentityResult<SessionTokens>.Fail(IdentityOutcome.SignInFailed);
        }

        var lockout = await _store.GetLockoutAsync(email!.Value, cancellationToken);
        if (lockout.IsLocked(_clock.UtcNow))
        {
            await RecordFailureAsync(email.Value, cancellationToken);
            return IdentityResult<SessionTokens>.Fail(IdentityOutcome.SignInFailed);
        }

        var user = await _store.FindUserByEmailAsync(email, cancellationToken);
        if (user is null || !_passwordHasher.Verify(user.PasswordHash, command.Password!))
        {
            lockout.RecordFailure(_clock.UtcNow);
            await _store.SaveLockoutAsync(lockout, cancellationToken);
            await RecordFailureAsync(email.Value, cancellationToken);
            return IdentityResult<SessionTokens>.Fail(IdentityOutcome.SignInFailed);
        }

        lockout.RecordSuccess();
        await _store.SaveLockoutAsync(lockout, cancellationToken);

        var organization = await _store.FindOrganizationForSessionAsync(user.TenantId, cancellationToken);
        if (organization is null)
        {
            return IdentityResult<SessionTokens>.Fail(IdentityOutcome.SignInFailed);
        }

        var access = _tokens.IssueAccessToken(user.Id, user.TenantId, user.Role);
        var refresh = _tokens.CreateRefreshToken();
        await _store.SaveRefreshTokenAsync(
            new StoredRefreshToken(user.Id, user.TenantId, _tokens.HashRefreshToken(refresh), _clock.UtcNow),
            cancellationToken);
        return IdentityResult<SessionTokens>.Ok(
            new SessionTokens(access.Value, access.ExpiresAt, refresh, user.Id, user.TenantId, organization.Name));
    }

    private async Task RecordFailureAsync(string? email, CancellationToken cancellationToken)
    {
        EmailAddress.TryCreate(email, out var parsed);
        var actor = parsed?.Value ?? "unknown";
        await _store.AppendEventAsync(EventLogEntry.SignInFailed(Guid.NewGuid(), actor, _clock.UtcNow), cancellationToken);
    }
}
