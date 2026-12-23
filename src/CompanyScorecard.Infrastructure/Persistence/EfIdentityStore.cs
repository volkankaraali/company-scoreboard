using CompanyScorecard.Application.Identity;
using CompanyScorecard.Domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CompanyScorecard.Infrastructure.Persistence;

public sealed class EfIdentityStore : IIdentityStore
{
    private readonly ScorecardDbContext _db;

    public EfIdentityStore(ScorecardDbContext db)
    {
        _db = db;
    }

    public Task<bool> EmailExistsAsync(EmailAddress email, CancellationToken cancellationToken) =>
        _db.Users.IgnoreQueryFilters().AnyAsync(user => user.Email == email.Value, cancellationToken);

    public async Task AddOrganizationWithOwnerAsync(Organization organization, User owner, CancellationToken cancellationToken)
    {
        _db.Organizations.Add(new OrganizationRecord { Id = organization.Id, TenantId = organization.Id, Name = organization.Name });
        _db.Users.Add(new UserRecord
        {
            Id = owner.Id,
            TenantId = owner.TenantId,
            Name = owner.Name,
            Email = owner.Email.Value,
            PasswordHash = owner.PasswordHash,
            Role = owner.Role,
        });

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new EmailTakenException();
        }
    }

    public async Task<User?> FindUserByEmailAsync(EmailAddress email, CancellationToken cancellationToken)
    {
        var record = await _db.Users.IgnoreQueryFilters()
            .SingleOrDefaultAsync(user => user.Email == email.Value, cancellationToken);
        return record is null ? null : ToUser(record);
    }

    public async Task<User?> FindUserByIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        var record = await _db.Users.IgnoreQueryFilters()
            .SingleOrDefaultAsync(user => user.Id == userId, cancellationToken);
        return record is null ? null : ToUser(record);
    }

    public async Task<Organization?> FindOrganizationByIdAsync(Guid organizationId, CancellationToken cancellationToken)
    {
        _db.EnsureTenantContextForBusinessQuery();
        var record = await _db.Organizations.SingleOrDefaultAsync(organization => organization.TenantId == organizationId, cancellationToken);
        return record is null ? null : ToOrganization(record);
    }

    public async Task<Organization?> FindOrganizationForSessionAsync(Guid organizationId, CancellationToken cancellationToken)
    {
        var record = await _db.Organizations.IgnoreQueryFilters()
            .SingleOrDefaultAsync(organization => organization.TenantId == organizationId, cancellationToken);
        return record is null ? null : ToOrganization(record);
    }

    public async Task<SignInLockout> GetLockoutAsync(string email, CancellationToken cancellationToken)
    {
        var record = await _db.SignInLockouts.SingleOrDefaultAsync(x => x.Email == email, cancellationToken);
        return record is null
            ? SignInLockout.Start(email)
            : SignInLockout.Restore(record.Email, record.FailureCount, record.LockedUntil);
    }

    public async Task SaveLockoutAsync(SignInLockout lockout, CancellationToken cancellationToken)
    {
        var record = await _db.SignInLockouts.SingleOrDefaultAsync(x => x.Email == lockout.Email, cancellationToken);
        if (record is null)
        {
            _db.SignInLockouts.Add(new SignInLockoutRecord
            {
                Email = lockout.Email,
                FailureCount = lockout.FailureCount,
                LockedUntil = lockout.LockedUntil,
            });
        }
        else
        {
            record.FailureCount = lockout.FailureCount;
            record.LockedUntil = lockout.LockedUntil;
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task AppendEventAsync(EventLogEntry entry, CancellationToken cancellationToken)
    {
        _db.EventLog.Add(new EventLogRecord
        {
            Id = entry.Id,
            TenantId = entry.TenantId,
            EventType = entry.EventType,
            Actor = entry.Actor,
            OccurredAt = entry.OccurredAt,
            Detail = entry.Detail,
        });
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveRefreshTokenAsync(StoredRefreshToken token, CancellationToken cancellationToken)
    {
        _db.RefreshTokens.Add(new RefreshTokenRecord
        {
            TokenHash = token.TokenHash,
            UserId = token.UserId,
            TenantId = token.TenantId,
            CreatedAt = token.CreatedAt,
        });
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<StoredRefreshToken?> FindRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken)
    {
        var record = await _db.RefreshTokens.SingleOrDefaultAsync(x => x.TokenHash == tokenHash, cancellationToken);
        return record is null
            ? null
            : new StoredRefreshToken(record.UserId, record.TenantId, record.TokenHash, record.CreatedAt);
    }

    public async Task DeleteRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken)
    {
        await _db.RefreshTokens.Where(x => x.TokenHash == tokenHash).ExecuteDeleteAsync(cancellationToken);
    }

    public async Task DeleteRefreshTokensForUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        await _db.RefreshTokens.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
    }

    private static User ToUser(UserRecord record)
    {
        EmailAddress.TryCreate(record.Email, out var email);
        User.TryCreateOwner(record.Id, record.TenantId, record.Name, email!, record.PasswordHash, out var user);
        return user!;
    }

    private static Organization ToOrganization(OrganizationRecord record)
    {
        Organization.TryCreate(record.Id, record.Name, out var organization);
        return organization!;
    }
}
