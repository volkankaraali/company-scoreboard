using CompanyScorecard.Domain;

namespace CompanyScorecard.Application.Identity;

public sealed record AcceptInvitationCommand(string? Token, string? Name, string? Password, string CallerKey = "unknown");

public sealed class AcceptInvitation
{
    private readonly IIdentityStore _store;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenIssuer _tokens;
    private readonly IClock _clock;

    public AcceptInvitation(IIdentityStore store, IPasswordHasher passwordHasher, ITokenIssuer tokens, IClock clock)
    {
        _store = store;
        _passwordHasher = passwordHasher;
        _tokens = tokens;
        _clock = clock;
    }

    public async Task<IdentityResult<SessionTokens>> HandleAsync(AcceptInvitationCommand command, CancellationToken cancellationToken)
    {
        var linkKey = string.IsNullOrWhiteSpace(command.Token)
            ? "link:missing"
            : $"link:{_tokens.HashRefreshToken(command.Token)}";
        var callerKey = $"caller:{command.CallerKey}";
        var now = _clock.UtcNow;
        var linkLock = await _store.GetInviteAcceptLockoutAsync(linkKey, cancellationToken);
        var callerLock = await _store.GetInviteAcceptLockoutAsync(callerKey, cancellationToken);
        if (linkLock.IsLocked(now) || callerLock.IsLocked(now))
        {
            await RecordFailureAsync(linkLock, callerLock, now, cancellationToken);
            await RefuseAsync(cancellationToken);
            return IdentityResult<SessionTokens>.Fail(IdentityOutcome.RateLimited);
        }

        if (!User.IsPasswordLongEnough(command.Password))
        {
            await RecordFailureAsync(linkLock, callerLock, now, cancellationToken);
            await RefuseAsync(cancellationToken);
            return IdentityResult<SessionTokens>.Fail(IdentityOutcome.InvalidInput);
        }

        var invitation = string.IsNullOrWhiteSpace(command.Token)
            ? null
            : await _store.FindInvitationByTokenHashAsync(_tokens.HashRefreshToken(command.Token), cancellationToken);
        if (invitation is null || !invitation.IsPending(now))
        {
            await RecordFailureAsync(linkLock, callerLock, now, cancellationToken);
            await RefuseAsync(cancellationToken);
            return IdentityResult<SessionTokens>.Fail(IdentityOutcome.NotFound);
        }

        var passwordHash = _passwordHasher.Hash(command.Password!);
        if (!User.TryCreate(Guid.NewGuid(), invitation.TenantId, command.Name, invitation.Email, passwordHash, invitation.Role, out var user))
        {
            await RecordFailureAsync(linkLock, callerLock, now, cancellationToken);
            await RefuseAsync(cancellationToken);
            return IdentityResult<SessionTokens>.Fail(IdentityOutcome.InvalidInput);
        }

        if (await _store.EmailExistsAsync(invitation.Email, cancellationToken) ||
            !invitation.TryConsume(now) ||
            !await _store.TryConsumeInvitationAndAddUserAsync(invitation, user!, cancellationToken))
        {
            await RecordFailureAsync(linkLock, callerLock, now, cancellationToken);
            await RefuseAsync(cancellationToken);
            return IdentityResult<SessionTokens>.Fail(IdentityOutcome.NotFound);
        }

        var organization = await _store.FindOrganizationForSessionAsync(invitation.TenantId, cancellationToken);
        if (organization is null)
        {
            await RefuseAsync(cancellationToken);
            return IdentityResult<SessionTokens>.Fail(IdentityOutcome.NotFound);
        }

        linkLock.RecordSuccess();
        callerLock.RecordSuccess();
        await _store.SaveInviteAcceptLockoutAsync(linkLock, cancellationToken);
        await _store.SaveInviteAcceptLockoutAsync(callerLock, cancellationToken);
        await _store.AppendEventAsync(
            EventLogEntry.InvitationAccepted(Guid.NewGuid(), invitation.TenantId, invitation.Email.Value, now),
            cancellationToken);
        return IdentityResult<SessionTokens>.Ok(
            await SessionIssuer.IssueAsync(_store, _tokens, _clock, user!, organization, cancellationToken));
    }

    private async Task RecordFailureAsync(
        InviteAcceptLockout linkLock,
        InviteAcceptLockout callerLock,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        linkLock.RecordFailure(now);
        callerLock.RecordFailure(now);
        await _store.SaveInviteAcceptLockoutAsync(linkLock, cancellationToken);
        await _store.SaveInviteAcceptLockoutAsync(callerLock, cancellationToken);
    }

    private Task RefuseAsync(CancellationToken cancellationToken) =>
        _store.AppendEventAsync(
            EventLogEntry.InvitationActionRefused(Guid.NewGuid(), _clock.UtcNow),
            cancellationToken);
}
