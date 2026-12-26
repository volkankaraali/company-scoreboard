using CompanyScorecard.Domain;

namespace CompanyScorecard.Application.Identity;

public sealed class GetInvitation
{
    private readonly IIdentityStore _store;
    private readonly ITokenIssuer _tokens;
    private readonly IClock _clock;

    public GetInvitation(IIdentityStore store, ITokenIssuer tokens, IClock clock)
    {
        _store = store;
        _tokens = tokens;
        _clock = clock;
    }

    public async Task<IdentityResult<InvitationPreview>> HandleAsync(
        string? token,
        string callerKey,
        CancellationToken cancellationToken)
    {
        var linkKey = string.IsNullOrWhiteSpace(token)
            ? "link:missing"
            : $"link:{_tokens.HashRefreshToken(token)}";
        var callerLockKey = $"caller:{callerKey}";
        var now = _clock.UtcNow;
        var linkLock = await _store.GetInviteAcceptLockoutAsync(linkKey, cancellationToken);
        var callerLock = await _store.GetInviteAcceptLockoutAsync(callerLockKey, cancellationToken);
        if (linkLock.IsLocked(now) || callerLock.IsLocked(now))
        {
            await RecordFailureAsync(linkLock, callerLock, now, cancellationToken);
            await RefuseAsync(cancellationToken);
            return IdentityResult<InvitationPreview>.Fail(IdentityOutcome.RateLimited);
        }

        if (string.IsNullOrWhiteSpace(token))
        {
            return await RefuseAndLockAsync(linkLock, callerLock, now, cancellationToken);
        }

        var invitation = await _store.FindInvitationByTokenHashAsync(_tokens.HashRefreshToken(token), cancellationToken);
        if (invitation is null || !invitation.IsPending(now))
        {
            return await RefuseAndLockAsync(linkLock, callerLock, now, cancellationToken);
        }

        var organization = await _store.FindOrganizationForSessionAsync(invitation.TenantId, cancellationToken);
        if (organization is null)
        {
            return await RefuseAndLockAsync(linkLock, callerLock, now, cancellationToken);
        }

        return IdentityResult<InvitationPreview>.Ok(
            new InvitationPreview(organization.Name, invitation.Email.Value, invitation.Role));
    }

    private async Task<IdentityResult<InvitationPreview>> RefuseAndLockAsync(
        InviteAcceptLockout linkLock,
        InviteAcceptLockout callerLock,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        await RecordFailureAsync(linkLock, callerLock, now, cancellationToken);
        await RefuseAsync(cancellationToken);
        return IdentityResult<InvitationPreview>.Fail(IdentityOutcome.NotFound);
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
