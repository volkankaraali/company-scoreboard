using CompanyScorecard.Application;
using Microsoft.EntityFrameworkCore;

namespace CompanyScorecard.Infrastructure.Persistence;

public sealed class ScorecardDbContext : DbContext
{
    private readonly ITenantContext _tenant;

    public ScorecardDbContext(DbContextOptions<ScorecardDbContext> options, ITenantContext tenant)
        : base(options)
    {
        _tenant = tenant;
    }

    public DbSet<OrganizationRecord> Organizations => Set<OrganizationRecord>();
    public DbSet<UserRecord> Users => Set<UserRecord>();
    public DbSet<EventLogRecord> EventLog => Set<EventLogRecord>();
    public DbSet<SignInLockoutRecord> SignInLockouts => Set<SignInLockoutRecord>();
    public DbSet<RefreshTokenRecord> RefreshTokens => Set<RefreshTokenRecord>();
    public DbSet<InvitationRecord> Invitations => Set<InvitationRecord>();
    public DbSet<InviteAcceptLockoutRecord> InviteAcceptLockouts => Set<InviteAcceptLockoutRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OrganizationRecord>(entity =>
        {
            entity.ToTable("organizations");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.TenantId).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(80).IsRequired();
            entity.HasQueryFilter(x => _tenant.HasTenant && x.TenantId == _tenant.TenantId);
        });

        modelBuilder.Entity<UserRecord>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Email).HasMaxLength(320).IsRequired();
            entity.HasIndex(x => x.Email).IsUnique();
            entity.Property(x => x.Name).HasMaxLength(80).IsRequired();
            entity.Property(x => x.PasswordHash).IsRequired();
            entity.Property(x => x.Role).HasMaxLength(32).IsRequired();
            entity.HasQueryFilter(x => _tenant.HasTenant && x.TenantId == _tenant.TenantId);
        });

        modelBuilder.Entity<EventLogRecord>(entity =>
        {
            entity.ToTable("event_log");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.EventType).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Actor).HasMaxLength(320).IsRequired();
            entity.Property(x => x.Detail).HasMaxLength(500).IsRequired();
        });

        modelBuilder.Entity<SignInLockoutRecord>(entity =>
        {
            entity.ToTable("sign_in_lockouts");
            entity.HasKey(x => x.Email);
            entity.Property(x => x.Email).HasMaxLength(320);
        });

        modelBuilder.Entity<RefreshTokenRecord>(entity =>
        {
            entity.ToTable("refresh_tokens");
            entity.HasKey(x => x.TokenHash);
            entity.Property(x => x.TokenHash).HasMaxLength(128);
        });

        modelBuilder.Entity<InvitationRecord>(entity =>
        {
            entity.ToTable("invitations");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Email).HasMaxLength(320).IsRequired();
            entity.Property(x => x.Role).HasMaxLength(32).IsRequired();
            entity.Property(x => x.TokenHash).HasMaxLength(128).IsRequired();
            entity.HasIndex(x => x.TokenHash).IsUnique();
            entity.Property(x => x.TokenSecret).HasMaxLength(128).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(32).IsRequired();
            entity.HasIndex(x => new { x.TenantId, x.Email })
                .IsUnique()
                .HasFilter("\"Status\" = 'Pending'");
            entity.HasQueryFilter(x => _tenant.HasTenant && x.TenantId == _tenant.TenantId);
        });

        modelBuilder.Entity<InviteAcceptLockoutRecord>(entity =>
        {
            entity.ToTable("invite_accept_lockouts");
            entity.HasKey(x => x.Key);
            entity.Property(x => x.Key).HasMaxLength(200);
        });
    }

    public void EnsureTenantContextForBusinessQuery()
    {
        if (!_tenant.HasTenant)
        {
            throw new InvalidOperationException("A business query requires tenant context.");
        }
    }
}

public sealed class OrganizationRecord
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
}

public sealed class UserRecord
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}

public sealed class EventLogRecord
{
    public Guid Id { get; set; }
    public Guid? TenantId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Actor { get; set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; set; }
    public string Detail { get; set; } = string.Empty;
}

public sealed class SignInLockoutRecord
{
    public string Email { get; set; } = string.Empty;
    public int FailureCount { get; set; }
    public DateTimeOffset? LockedUntil { get; set; }
}

public sealed class RefreshTokenRecord
{
    public string TokenHash { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public Guid TenantId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class InvitationRecord
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string TokenHash { get; set; } = string.Empty;
    public string TokenSecret { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public string Status { get; set; } = string.Empty;
}

public sealed class InviteAcceptLockoutRecord
{
    public string Key { get; set; } = string.Empty;
    public int FailureCount { get; set; }
    public DateTimeOffset? LockedUntil { get; set; }
}
