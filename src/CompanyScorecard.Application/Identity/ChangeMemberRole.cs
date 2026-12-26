using CompanyScorecard.Domain;

namespace CompanyScorecard.Application.Identity;

public sealed record ChangeMemberRoleCommand(Guid MemberId, string? Role);

public sealed class ChangeMemberRole
{
    private readonly IIdentityStore _store;
    private readonly ITenantContext _tenant;
    private readonly IClock _clock;

    public ChangeMemberRole(IIdentityStore store, ITenantContext tenant, IClock clock)
    {
        _store = store;
        _tenant = tenant;
        _clock = clock;
    }

    public async Task<IdentityResult<MemberView>> HandleAsync(ChangeMemberRoleCommand command, CancellationToken cancellationToken)
    {
        var access = await OwnerAccess.RequireOwnerAsync(_store, _tenant, _clock, cancellationToken);
        if (access.Owner is null)
        {
            return IdentityResult<MemberView>.Fail(access.Outcome);
        }

        if (!Role.TryParse(command.Role, out var role))
        {
            return IdentityResult<MemberView>.Fail(IdentityOutcome.InvalidInput);
        }

        return await _store.WithTenantMemberLockAsync(
            _tenant.TenantId,
            () => ChangeUnderLockAsync(command.MemberId, role, access.Owner, cancellationToken),
            cancellationToken);
    }

    private async Task<IdentityResult<MemberView>> ChangeUnderLockAsync(
        Guid memberId,
        string role,
        User owner,
        CancellationToken cancellationToken)
    {
        var member = await _store.FindUserByIdAsync(memberId, cancellationToken);
        if (member is null || member.TenantId != _tenant.TenantId)
        {
            return IdentityResult<MemberView>.Fail(IdentityOutcome.NotFound);
        }

        var owners = await _store.CountOwnersAsync(_tenant.TenantId, cancellationToken);
        if (!member.TryChangeRole(role, owners, out var updated))
        {
            return IdentityResult<MemberView>.Fail(
                Role.IsOwner(member.Role) && !Role.IsOwner(role) && owners <= 1
                    ? IdentityOutcome.LastOwner
                    : IdentityOutcome.InvalidInput);
        }

        await _store.SaveUserAsync(updated!, cancellationToken);
        await _store.AppendEventAsync(
            EventLogEntry.MemberRoleChanged(Guid.NewGuid(), _tenant.TenantId, owner.Email.Value, _clock.UtcNow),
            cancellationToken);
        return IdentityResult<MemberView>.Ok(new MemberView(updated!.Id, updated.Name, updated.Email.Value, updated.Role));
    }
}
