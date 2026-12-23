using CompanyScorecard.Domain;

namespace CompanyScorecard.Application.Identity;

public sealed record StoredRefreshToken(Guid UserId, Guid TenantId, string TokenHash, DateTimeOffset CreatedAt);

public interface IIdentityStore
{
    Task<bool> EmailExistsAsync(EmailAddress email, CancellationToken cancellationToken);
    Task AddOrganizationWithOwnerAsync(Organization organization, User owner, CancellationToken cancellationToken);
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
}
