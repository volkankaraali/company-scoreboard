using CompanyScorecard.Domain;

namespace CompanyScorecard.Application.Identity;

public sealed class ListMembers
{
    private readonly IIdentityStore _store;
    private readonly ITenantContext _tenant;
    private readonly IClock _clock;

    public ListMembers(IIdentityStore store, ITenantContext tenant, IClock clock)
    {
        _store = store;
        _tenant = tenant;
        _clock = clock;
    }

    public async Task<IdentityResult<MembersView>> HandleAsync(CancellationToken cancellationToken)
    {
        var access = await OwnerAccess.RequireOwnerAsync(_store, _tenant, _clock, cancellationToken);
        if (access.Owner is null)
        {
            return IdentityResult<MembersView>.Fail(access.Outcome);
        }

        var members = (await _store.ListMembersAsync(cancellationToken))
            .OrderBy(user => Role.IsOwner(user.Role) ? 0 : 1)
            .ThenBy(user => user.Name, StringComparer.OrdinalIgnoreCase)
            .Select(user => new MemberView(user.Id, user.Name, user.Email.Value, user.Role))
            .ToList();
        var pending = (await _store.ListPendingInvitationsAsync(_clock.UtcNow, cancellationToken))
            .OrderBy(invitation => invitation.CreatedAt)
            .Select(invitation => new PendingInvitationView(
                invitation.Id,
                invitation.Email.Value,
                invitation.Role,
                invitation.TokenSecret,
                invitation.CreatedAt))
            .ToList();
        return IdentityResult<MembersView>.Ok(new MembersView(members, pending));
    }
}
