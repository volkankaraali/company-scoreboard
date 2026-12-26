using CompanyScorecard.Domain;

namespace CompanyScorecard.Application.Identity;

public sealed class RevokeInvitation
{
    private readonly IIdentityStore _store;
    private readonly ITenantContext _tenant;
    private readonly IClock _clock;

    public RevokeInvitation(IIdentityStore store, ITenantContext tenant, IClock clock)
    {
        _store = store;
        _tenant = tenant;
        _clock = clock;
    }

    public async Task<IdentityResult<bool>> HandleAsync(Guid invitationId, CancellationToken cancellationToken)
    {
        var access = await OwnerAccess.RequireOwnerAsync(_store, _tenant, _clock, cancellationToken);
        if (access.Owner is null)
        {
            return IdentityResult<bool>.Fail(access.Outcome);
        }

        var invitation = await _store.FindInvitationByIdAsync(invitationId, cancellationToken);
        if (invitation is null || invitation.TenantId != _tenant.TenantId || !invitation.TryRevoke())
        {
            return IdentityResult<bool>.Fail(IdentityOutcome.NotFound);
        }

        await _store.SaveInvitationAsync(invitation, cancellationToken);
        await _store.AppendEventAsync(
            EventLogEntry.InvitationRevoked(Guid.NewGuid(), _tenant.TenantId, access.Owner.Email.Value, _clock.UtcNow),
            cancellationToken);
        return IdentityResult<bool>.Ok(true);
    }
}
