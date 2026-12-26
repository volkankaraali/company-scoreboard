using CompanyScorecard.Domain;

namespace CompanyScorecard.Application.Identity;

public enum IdentityOutcome
{
    Success,
    InvalidInput,
    EmailTaken,
    SignInFailed,
    Unauthorized,
    NotFound,
    MissingTenant,
    LastOwner,
    RateLimited,
}

public sealed record SessionTokens(
    string AccessToken,
    DateTimeOffset AccessExpiresAt,
    string RefreshToken,
    Guid UserId,
    Guid TenantId,
    string OrganizationName,
    string Role);

public sealed record OrganizationView(Guid Id, string Name);

public sealed record MemberView(Guid Id, string Name, string Email, string Role);

public sealed record PendingInvitationView(
    Guid Id,
    string Email,
    string Role,
    string TokenSecret,
    DateTimeOffset CreatedAt);

public sealed record MembersView(IReadOnlyList<MemberView> Members, IReadOnlyList<PendingInvitationView> PendingInvitations);

public sealed record InvitationPreview(string OrganizationName, string Email, string Role);

public sealed record CreatedInvitation(Guid Id, string Email, string Role, string TokenSecret);

public sealed record IdentityResult<T>(IdentityOutcome Outcome, T? Value)
{
    public static IdentityResult<T> Ok(T value) => new(IdentityOutcome.Success, value);
    public static IdentityResult<T> Fail(IdentityOutcome outcome) => new(outcome, default);
}

internal static class SessionIssuer
{
    public static async Task<SessionTokens> IssueAsync(
        IIdentityStore store,
        ITokenIssuer tokens,
        IClock clock,
        User user,
        Organization organization,
        CancellationToken cancellationToken)
    {
        var access = tokens.IssueAccessToken(user.Id, user.TenantId, user.Role);
        var refresh = tokens.CreateRefreshToken();
        await store.SaveRefreshTokenAsync(
            new StoredRefreshToken(user.Id, user.TenantId, tokens.HashRefreshToken(refresh), clock.UtcNow),
            cancellationToken);
        return new SessionTokens(access.Value, access.ExpiresAt, refresh, user.Id, user.TenantId, organization.Name, user.Role);
    }
}

internal static class OwnerAccess
{
    public static async Task<(IdentityOutcome Outcome, User? Owner)> RequireOwnerAsync(
        IIdentityStore store,
        ITenantContext tenant,
        IClock clock,
        CancellationToken cancellationToken)
    {
        if (!tenant.HasTenant)
        {
            await store.AppendEventAsync(
                EventLogEntry.MemberActionRefused(Guid.NewGuid(), "anonymous", clock.UtcNow),
                cancellationToken);
            return (IdentityOutcome.MissingTenant, null);
        }

        var user = await store.FindUserByIdAsync(tenant.UserId, cancellationToken);
        if (user is null || user.TenantId != tenant.TenantId || !Role.IsOwner(tenant.Role))
        {
            await store.AppendEventAsync(
                EventLogEntry.MemberActionRefused(Guid.NewGuid(), "authenticated", clock.UtcNow),
                cancellationToken);
            return (IdentityOutcome.NotFound, null);
        }

        return (IdentityOutcome.Success, user);
    }
}
