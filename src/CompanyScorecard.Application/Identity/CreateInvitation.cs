using CompanyScorecard.Domain;

namespace CompanyScorecard.Application.Identity;

public sealed record CreateInvitationCommand(string? Email, string? Role);

public sealed class CreateInvitation
{
    private readonly IIdentityStore _store;
    private readonly ITenantContext _tenant;
    private readonly ITokenIssuer _tokens;
    private readonly IClock _clock;

    public CreateInvitation(IIdentityStore store, ITenantContext tenant, ITokenIssuer tokens, IClock clock)
    {
        _store = store;
        _tenant = tenant;
        _tokens = tokens;
        _clock = clock;
    }

    public async Task<IdentityResult<CreatedInvitation>> HandleAsync(CreateInvitationCommand command, CancellationToken cancellationToken)
    {
        var access = await OwnerAccess.RequireOwnerAsync(_store, _tenant, _clock, cancellationToken);
        if (access.Owner is null)
        {
            return IdentityResult<CreatedInvitation>.Fail(access.Outcome);
        }

        if (!EmailAddress.TryCreate(command.Email, out var email) || !Role.TryParse(command.Role, out var role))
        {
            return IdentityResult<CreatedInvitation>.Fail(IdentityOutcome.InvalidInput);
        }

        if (await _store.EmailExistsAsync(email!, cancellationToken))
        {
            return IdentityResult<CreatedInvitation>.Fail(IdentityOutcome.EmailTaken);
        }

        var existingPending = await _store.FindPendingInvitationByEmailAsync(_tenant.TenantId, email!, cancellationToken);
        if (existingPending is not null)
        {
            if (existingPending.IsPending(_clock.UtcNow))
            {
                return IdentityResult<CreatedInvitation>.Fail(IdentityOutcome.EmailTaken);
            }

            if (existingPending.TryRevoke())
            {
                await _store.SaveInvitationAsync(existingPending, cancellationToken);
            }
        }

        var secret = ToPathSafeSecret(_tokens.CreateRefreshToken());
        if (!Invitation.TryCreate(
                Guid.NewGuid(),
                _tenant.TenantId,
                email!,
                role,
                _tokens.HashRefreshToken(secret),
                secret,
                _clock.UtcNow,
                out var invitation))
        {
            return IdentityResult<CreatedInvitation>.Fail(IdentityOutcome.InvalidInput);
        }

        try
        {
            await _store.AddInvitationAsync(invitation!, cancellationToken);
        }
        catch (EmailTakenException)
        {
            return IdentityResult<CreatedInvitation>.Fail(IdentityOutcome.EmailTaken);
        }

        await _store.AppendEventAsync(
            EventLogEntry.InvitationCreated(Guid.NewGuid(), _tenant.TenantId, access.Owner.Email.Value, _clock.UtcNow),
            cancellationToken);
        return IdentityResult<CreatedInvitation>.Ok(
            new CreatedInvitation(invitation!.Id, invitation.Email.Value, invitation.Role, invitation.TokenSecret));
    }

    private static string ToPathSafeSecret(string secret) =>
        secret.Replace('+', '-').Replace('/', '_');
}
