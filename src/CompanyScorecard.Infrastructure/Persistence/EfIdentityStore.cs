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
        _db.Users.Add(ToRecord(owner));

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new EmailTakenException();
        }
    }

    public async Task AddUserAsync(User user, CancellationToken cancellationToken)
    {
        _db.Users.Add(ToRecord(user));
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

    public async Task<IReadOnlyList<User>> ListMembersAsync(CancellationToken cancellationToken)
    {
        _db.EnsureTenantContextForBusinessQuery();
        var records = await _db.Users.ToListAsync(cancellationToken);
        return records.Select(ToUser).Where(user => user is not null).Cast<User>().ToList();
    }

    public async Task<int> CountOwnersAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        _db.EnsureTenantContextForBusinessQuery();
        return await _db.Users.CountAsync(user => user.TenantId == tenantId && user.Role == Role.Owner, cancellationToken);
    }

    public async Task SaveUserAsync(User user, CancellationToken cancellationToken)
    {
        _db.EnsureTenantContextForBusinessQuery();
        var record = await _db.Users.SingleOrDefaultAsync(existing => existing.Id == user.Id, cancellationToken);
        if (record is null)
        {
            return;
        }

        record.Role = user.Role;
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<T> WithTenantMemberLockAsync<T>(Guid tenantId, Func<Task<T>> action, CancellationToken cancellationToken)
    {
        _db.EnsureTenantContextForBusinessQuery();
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        await _db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT \"Id\" FROM users WHERE \"TenantId\" = {tenantId} FOR UPDATE",
            cancellationToken);
        var result = await action();
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public Task<bool> PendingInvitationExistsAsync(Guid tenantId, EmailAddress email, CancellationToken cancellationToken)
    {
        _db.EnsureTenantContextForBusinessQuery();
        return _db.Invitations.AnyAsync(
            invitation => invitation.TenantId == tenantId && invitation.Email == email.Value && invitation.Status == Invitation.Pending,
            cancellationToken);
    }

    public async Task<Invitation?> FindPendingInvitationByEmailAsync(Guid tenantId, EmailAddress email, CancellationToken cancellationToken)
    {
        _db.EnsureTenantContextForBusinessQuery();
        var record = await _db.Invitations.SingleOrDefaultAsync(
            invitation => invitation.TenantId == tenantId && invitation.Email == email.Value && invitation.Status == Invitation.Pending,
            cancellationToken);
        return record is null ? null : ToInvitation(record);
    }

    public async Task AddInvitationAsync(Invitation invitation, CancellationToken cancellationToken)
    {
        _db.Invitations.Add(ToRecord(invitation));
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new EmailTakenException();
        }
    }

    public async Task<IReadOnlyList<Invitation>> ListPendingInvitationsAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        _db.EnsureTenantContextForBusinessQuery();
        var records = await _db.Invitations
            .Where(invitation => invitation.Status == Invitation.Pending && invitation.ExpiresAt > now)
            .ToListAsync(cancellationToken);
        return records.Select(ToInvitation).Where(invitation => invitation is not null).Cast<Invitation>().ToList();
    }

    public async Task<Invitation?> FindInvitationByIdAsync(Guid invitationId, CancellationToken cancellationToken)
    {
        _db.EnsureTenantContextForBusinessQuery();
        var record = await _db.Invitations.SingleOrDefaultAsync(invitation => invitation.Id == invitationId, cancellationToken);
        return record is null ? null : ToInvitation(record);
    }

    public async Task<Invitation?> FindInvitationByTokenHashAsync(string tokenHash, CancellationToken cancellationToken)
    {
        var record = await _db.Invitations.IgnoreQueryFilters()
            .SingleOrDefaultAsync(invitation => invitation.TokenHash == tokenHash, cancellationToken);
        return record is null ? null : ToInvitation(record);
    }

    public async Task SaveInvitationAsync(Invitation invitation, CancellationToken cancellationToken)
    {
        var record = await _db.Invitations.IgnoreQueryFilters()
            .SingleOrDefaultAsync(existing => existing.Id == invitation.Id, cancellationToken);
        if (record is null)
        {
            return;
        }

        record.Status = invitation.Status;
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> TryConsumeInvitationAndAddUserAsync(Invitation invitation, User user, CancellationToken cancellationToken)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var record = await _db.Invitations.IgnoreQueryFilters()
            .SingleOrDefaultAsync(existing => existing.Id == invitation.Id, cancellationToken);
        if (record is null || record.Status != Invitation.Pending)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        record.Status = Invitation.Consumed;
        _db.Users.Add(ToRecord(user));
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }
    }

    public async Task<InviteAcceptLockout> GetInviteAcceptLockoutAsync(string key, CancellationToken cancellationToken)
    {
        var record = await _db.InviteAcceptLockouts.SingleOrDefaultAsync(x => x.Key == key, cancellationToken);
        return record is null
            ? InviteAcceptLockout.Start(key)
            : InviteAcceptLockout.Restore(record.Key, record.FailureCount, record.LockedUntil);
    }

    public async Task SaveInviteAcceptLockoutAsync(InviteAcceptLockout lockout, CancellationToken cancellationToken)
    {
        var record = await _db.InviteAcceptLockouts.SingleOrDefaultAsync(x => x.Key == lockout.Key, cancellationToken);
        if (record is null)
        {
            _db.InviteAcceptLockouts.Add(new InviteAcceptLockoutRecord
            {
                Key = lockout.Key,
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

    private static UserRecord ToRecord(User user) => new()
    {
        Id = user.Id,
        TenantId = user.TenantId,
        Name = user.Name,
        Email = user.Email.Value,
        PasswordHash = user.PasswordHash,
        Role = user.Role,
    };

    private static InvitationRecord ToRecord(Invitation invitation) => new()
    {
        Id = invitation.Id,
        TenantId = invitation.TenantId,
        Email = invitation.Email.Value,
        Role = invitation.Role,
        TokenHash = invitation.TokenHash,
        TokenSecret = invitation.TokenSecret,
        CreatedAt = invitation.CreatedAt,
        ExpiresAt = invitation.ExpiresAt,
        Status = invitation.Status,
    };

    private static User? ToUser(UserRecord record)
    {
        EmailAddress.TryCreate(record.Email, out var email);
        User.TryRestore(record.Id, record.TenantId, record.Name, email!, record.PasswordHash, record.Role, out var user);
        return user;
    }

    private static Invitation? ToInvitation(InvitationRecord record)
    {
        EmailAddress.TryCreate(record.Email, out var email);
        return Invitation.Restore(
            record.Id,
            record.TenantId,
            email!,
            record.Role,
            record.TokenHash,
            record.TokenSecret,
            record.CreatedAt,
            record.ExpiresAt,
            record.Status);
    }

    private static Organization ToOrganization(OrganizationRecord record)
    {
        Organization.TryCreate(record.Id, record.Name, out var organization);
        return organization!;
    }
}
