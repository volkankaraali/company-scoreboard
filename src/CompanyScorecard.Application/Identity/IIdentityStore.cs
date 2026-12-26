using CompanyScorecard.Domain;

namespace CompanyScorecard.Application.Identity;

public sealed record StoredRefreshToken(Guid UserId, Guid TenantId, string TokenHash, DateTimeOffset CreatedAt);

public interface IIdentityStore
{
    Task<bool> EmailExistsAsync(EmailAddress email, CancellationToken cancellationToken);
    Task AddOrganizationWithOwnerAsync(Organization organization, User owner, CancellationToken cancellationToken);
    Task AddUserAsync(User user, CancellationToken cancellationToken);
    Task<User?> FindUserByEmailAsync(EmailAddress email, CancellationToken cancellationToken);
    Task<User?> FindUserByIdAsync(Guid userId, CancellationToken cancellationToken);
    Task<Organization?> FindOrganizationByIdAsync(Guid organizationId, CancellationToken cancellationToken);
    Task<Organization?> FindOrganizationForSessionAsync(Guid organizationId, CancellationToken cancellationToken);
    Task<SignInLockout> GetLockoutAsync(string email, CancellationToken cancellationToken);
    Task SaveLockoutAsync(SignInLockout lockout, CancellationToken cancellationToken);
    Task AppendEventAsync(EventLogEntry entry, CancellationToken cancellationToken);
    Task SaveRefreshTokenAsync(StoredRefreshToken token, CancellationToken cancellationToken);
    Task<StoredRefreshToken?> FindRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken);
    Task DeleteRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken);
    Task DeleteRefreshTokensForUserAsync(Guid userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<User>> ListMembersAsync(CancellationToken cancellationToken);
    Task<int> CountOwnersAsync(Guid tenantId, CancellationToken cancellationToken);
    Task SaveUserAsync(User user, CancellationToken cancellationToken);
    Task<T> WithTenantMemberLockAsync<T>(Guid tenantId, Func<Task<T>> action, CancellationToken cancellationToken);
    Task<bool> PendingInvitationExistsAsync(Guid tenantId, EmailAddress email, CancellationToken cancellationToken);
    Task<Invitation?> FindPendingInvitationByEmailAsync(Guid tenantId, EmailAddress email, CancellationToken cancellationToken);
    Task AddInvitationAsync(Invitation invitation, CancellationToken cancellationToken);
    Task<IReadOnlyList<Invitation>> ListPendingInvitationsAsync(DateTimeOffset now, CancellationToken cancellationToken);
    Task<Invitation?> FindInvitationByIdAsync(Guid invitationId, CancellationToken cancellationToken);
    Task<Invitation?> FindInvitationByTokenHashAsync(string tokenHash, CancellationToken cancellationToken);
    Task SaveInvitationAsync(Invitation invitation, CancellationToken cancellationToken);
    Task<bool> TryConsumeInvitationAndAddUserAsync(Invitation invitation, User user, CancellationToken cancellationToken);
    Task<InviteAcceptLockout> GetInviteAcceptLockoutAsync(string key, CancellationToken cancellationToken);
    Task SaveInviteAcceptLockoutAsync(InviteAcceptLockout lockout, CancellationToken cancellationToken);
}
