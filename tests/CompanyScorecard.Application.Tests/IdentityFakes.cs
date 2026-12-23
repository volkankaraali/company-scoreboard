using CompanyScorecard.Application;
using CompanyScorecard.Application.Identity;
using CompanyScorecard.Domain;

namespace CompanyScorecard.Application.Tests;

internal sealed class FixedClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);
}

internal sealed class FakePasswordHasher : IPasswordHasher
{
    public string Hash(string password) => $"hash:{password}";

    public bool Verify(string passwordHash, string password) => passwordHash == Hash(password);
}

internal sealed class FakeTokenIssuer : ITokenIssuer
{
    private int _refresh;

    public AccessToken IssueAccessToken(Guid userId, Guid tenantId, string role) =>
        new($"access:{userId}:{tenantId}:{role}", DateTimeOffset.UtcNow.AddMinutes(15));

    public string CreateRefreshToken() => $"refresh:{++_refresh}";

    public string HashRefreshToken(string refreshToken) => $"hashed:{refreshToken}";
}

internal sealed class FakeTenantContext : ITenantContext
{
    public bool HasTenant { get; set; }
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
}

internal sealed class InMemoryIdentityStore : IIdentityStore
{
    public List<Organization> Organizations { get; } = [];
    public List<User> Users { get; } = [];
    public List<EventLogEntry> Events { get; } = [];
    public Dictionary<string, SignInLockout> Lockouts { get; } = new(StringComparer.Ordinal);
    public List<StoredRefreshToken> RefreshTokens { get; } = [];

    public Task<bool> EmailExistsAsync(EmailAddress email, CancellationToken cancellationToken) =>
        Task.FromResult(Users.Any(user => user.Email.Equals(email)));

    public Task AddOrganizationWithOwnerAsync(Organization organization, User owner, CancellationToken cancellationToken)
    {
        if (Users.Any(user => user.Email.Equals(owner.Email)))
        {
            throw new EmailTakenException();
        }

        Organizations.Add(organization);
        Users.Add(owner);
        return Task.CompletedTask;
    }

    public Task<User?> FindUserByEmailAsync(EmailAddress email, CancellationToken cancellationToken) =>
        Task.FromResult(Users.SingleOrDefault(user => user.Email.Equals(email)));

    public Task<User?> FindUserByIdAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(Users.SingleOrDefault(user => user.Id == userId));

    public Task<Organization?> FindOrganizationByIdAsync(Guid organizationId, CancellationToken cancellationToken) =>
        Task.FromResult(Organizations.SingleOrDefault(organization => organization.Id == organizationId));

    public Task<Organization?> FindOrganizationForSessionAsync(Guid organizationId, CancellationToken cancellationToken) =>
        FindOrganizationByIdAsync(organizationId, cancellationToken);

    public Task<SignInLockout> GetLockoutAsync(string email, CancellationToken cancellationToken)
    {
        if (!Lockouts.TryGetValue(email, out var lockout))
        {
            lockout = SignInLockout.Start(email);
            Lockouts[email] = lockout;
        }

        return Task.FromResult(lockout);
    }

    public Task SaveLockoutAsync(SignInLockout lockout, CancellationToken cancellationToken)
    {
        Lockouts[lockout.Email] = lockout;
        return Task.CompletedTask;
    }

    public Task AppendEventAsync(EventLogEntry entry, CancellationToken cancellationToken)
    {
        Events.Add(entry);
        return Task.CompletedTask;
    }

    public Task SaveRefreshTokenAsync(StoredRefreshToken token, CancellationToken cancellationToken)
    {
        RefreshTokens.Add(token);
        return Task.CompletedTask;
    }

    public Task<StoredRefreshToken?> FindRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken) =>
        Task.FromResult(RefreshTokens.SingleOrDefault(token => token.TokenHash == tokenHash));

    public Task DeleteRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken)
    {
        RefreshTokens.RemoveAll(token => token.TokenHash == tokenHash);
        return Task.CompletedTask;
    }

    public Task DeleteRefreshTokensForUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        RefreshTokens.RemoveAll(token => token.UserId == userId);
        return Task.CompletedTask;
    }
}
