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
    public string Role { get; set; } = string.Empty;
}

internal sealed class InMemoryIdentityStore : IIdentityStore
{
    public List<Organization> Organizations { get; } = [];
    public List<User> Users { get; } = [];
    public List<Invitation> Invitations { get; } = [];
    public List<EventLogEntry> Events { get; } = [];
    public Dictionary<string, SignInLockout> Lockouts { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, InviteAcceptLockout> InviteLockouts { get; } = new(StringComparer.Ordinal);
    public List<StoredRefreshToken> RefreshTokens { get; } = [];
    public Guid? TenantFilter { get; set; }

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

    public Task AddUserAsync(User user, CancellationToken cancellationToken)
    {
        if (Users.Any(existing => existing.Email.Equals(user.Email)))
        {
            throw new EmailTakenException();
        }

        Users.Add(user);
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

    public Task<IReadOnlyList<User>> ListMembersAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<User> members = TenantFilter is { } tenantId
            ? Users.Where(user => user.TenantId == tenantId).ToList()
            : Users.ToList();
        return Task.FromResult(members);
    }

    public Task<int> CountOwnersAsync(Guid tenantId, CancellationToken cancellationToken) =>
        Task.FromResult(Users.Count(user => user.TenantId == tenantId && Role.IsOwner(user.Role)));

    public Task SaveUserAsync(User user, CancellationToken cancellationToken)
    {
        var index = Users.FindIndex(existing => existing.Id == user.Id);
        if (index >= 0)
        {
            Users[index] = user;
        }

        return Task.CompletedTask;
    }

    public Task<T> WithTenantMemberLockAsync<T>(Guid tenantId, Func<Task<T>> action, CancellationToken cancellationToken) =>
        action();

    public Task<bool> PendingInvitationExistsAsync(Guid tenantId, EmailAddress email, CancellationToken cancellationToken) =>
        Task.FromResult(Invitations.Any(invitation =>
            invitation.TenantId == tenantId &&
            invitation.Email.Equals(email) &&
            invitation.Status == Invitation.Pending));

    public Task<Invitation?> FindPendingInvitationByEmailAsync(Guid tenantId, EmailAddress email, CancellationToken cancellationToken) =>
        Task.FromResult(Invitations.SingleOrDefault(invitation =>
            invitation.TenantId == tenantId &&
            invitation.Email.Equals(email) &&
            invitation.Status == Invitation.Pending));

    public Task AddInvitationAsync(Invitation invitation, CancellationToken cancellationToken)
    {
        if (Invitations.Any(existing =>
                existing.TenantId == invitation.TenantId &&
                existing.Email.Equals(invitation.Email) &&
                existing.Status == Invitation.Pending))
        {
            throw new EmailTakenException();
        }

        Invitations.Add(invitation);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Invitation>> ListPendingInvitationsAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        IReadOnlyList<Invitation> pending = Invitations
            .Where(invitation => invitation.IsPending(now) && (TenantFilter is null || invitation.TenantId == TenantFilter))
            .ToList();
        return Task.FromResult(pending);
    }

    public Task<Invitation?> FindInvitationByIdAsync(Guid invitationId, CancellationToken cancellationToken) =>
        Task.FromResult(Invitations.SingleOrDefault(invitation =>
            invitation.Id == invitationId && (TenantFilter is null || invitation.TenantId == TenantFilter)));

    public Task<Invitation?> FindInvitationByTokenHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        Task.FromResult(Invitations.SingleOrDefault(invitation => invitation.TokenHash == tokenHash));

    public Task SaveInvitationAsync(Invitation invitation, CancellationToken cancellationToken)
    {
        var index = Invitations.FindIndex(existing => existing.Id == invitation.Id);
        if (index >= 0)
        {
            Invitations[index] = invitation;
        }

        return Task.CompletedTask;
    }

    public Task<bool> TryConsumeInvitationAndAddUserAsync(Invitation invitation, User user, CancellationToken cancellationToken)
    {
        if (Users.Any(existing => existing.Email.Equals(user.Email)))
        {
            return Task.FromResult(false);
        }

        var stored = Invitations.SingleOrDefault(existing => existing.Id == invitation.Id);
        if (stored is null || stored.Status != Invitation.Pending)
        {
            return Task.FromResult(false);
        }

        Users.Add(user);
        return Task.FromResult(true);
    }

    public Task<InviteAcceptLockout> GetInviteAcceptLockoutAsync(string key, CancellationToken cancellationToken)
    {
        if (!InviteLockouts.TryGetValue(key, out var lockout))
        {
            lockout = InviteAcceptLockout.Start(key);
            InviteLockouts[key] = lockout;
        }

        return Task.FromResult(lockout);
    }

    public Task SaveInviteAcceptLockoutAsync(InviteAcceptLockout lockout, CancellationToken cancellationToken)
    {
        InviteLockouts[lockout.Key] = lockout;
        return Task.CompletedTask;
    }
}
