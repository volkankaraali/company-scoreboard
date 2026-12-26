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

    public async Task<IdentityResult<InvitationPreview>> HandleAsync(string? token, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return await RefuseAsync(cancellationToken);
        }

        var invitation = await _store.FindInvitationByTokenHashAsync(_tokens.HashRefreshToken(token), cancellationToken);
        if (invitation is null || !invitation.IsPending(_clock.UtcNow))
        {
            return await RefuseAsync(cancellationToken);
        }

        var organization = await _store.FindOrganizationForSessionAsync(invitation.TenantId, cancellationToken);
        if (organization is null)
        {
            return await RefuseAsync(cancellationToken);
        }

        return IdentityResult<InvitationPreview>.Ok(
            new InvitationPreview(organization.Name, invitation.Email.Value, invitation.Role));
    }

    private async Task<IdentityResult<InvitationPreview>> RefuseAsync(CancellationToken cancellationToken)
    {
        await _store.AppendEventAsync(
            EventLogEntry.InvitationActionRefused(Guid.NewGuid(), _clock.UtcNow),
            cancellationToken);
        return IdentityResult<InvitationPreview>.Fail(IdentityOutcome.NotFound);
    }
}
