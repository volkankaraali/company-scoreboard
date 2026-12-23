using CompanyScorecard.Domain;

namespace CompanyScorecard.Application.Identity;

public sealed record CreateOrganizationCommand(string? OrganizationName, string? PersonName, string? Email, string? Password);

public sealed class CreateOrganization
{
    private readonly IIdentityStore _store;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenIssuer _tokens;
    private readonly IClock _clock;

    public CreateOrganization(IIdentityStore store, IPasswordHasher passwordHasher, ITokenIssuer tokens, IClock clock)
    {
        _store = store;
        _passwordHasher = passwordHasher;
        _tokens = tokens;
        _clock = clock;
    }

    public async Task<IdentityResult<SessionTokens>> HandleAsync(CreateOrganizationCommand command, CancellationToken cancellationToken)
    {
        if (!EmailAddress.TryCreate(command.Email, out var email) ||
            !User.IsPasswordLongEnough(command.Password) ||
            !Organization.TryCreate(Guid.NewGuid(), command.OrganizationName, out var organization))
        {
            return IdentityResult<SessionTokens>.Fail(IdentityOutcome.InvalidInput);
        }

        var passwordHash = _passwordHasher.Hash(command.Password!);
        if (!User.TryCreateOwner(Guid.NewGuid(), organization!.Id, command.PersonName, email!, passwordHash, out var owner))
        {
            return IdentityResult<SessionTokens>.Fail(IdentityOutcome.InvalidInput);
        }

        if (await _store.EmailExistsAsync(email!, cancellationToken))
        {
            return IdentityResult<SessionTokens>.Fail(IdentityOutcome.EmailTaken);
        }

        try
        {
            await _store.AddOrganizationWithOwnerAsync(organization, owner!, cancellationToken);
        }
        catch (EmailTakenException)
        {
            return IdentityResult<SessionTokens>.Fail(IdentityOutcome.EmailTaken);
        }

        return IdentityResult<SessionTokens>.Ok(await IssueSessionAsync(owner!, organization, cancellationToken));
    }

    private async Task<SessionTokens> IssueSessionAsync(User user, Organization organization, CancellationToken cancellationToken)
    {
        var access = _tokens.IssueAccessToken(user.Id, user.TenantId, user.Role);
        var refresh = _tokens.CreateRefreshToken();
        await _store.SaveRefreshTokenAsync(
            new StoredRefreshToken(user.Id, user.TenantId, _tokens.HashRefreshToken(refresh), _clock.UtcNow),
            cancellationToken);
        return new SessionTokens(access.Value, access.ExpiresAt, refresh, user.Id, user.TenantId, organization.Name);
    }
}

public sealed class EmailTakenException : Exception;
