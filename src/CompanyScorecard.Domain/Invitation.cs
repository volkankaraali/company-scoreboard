namespace CompanyScorecard.Domain;

public sealed class Invitation
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    public const string Pending = "Pending";
    public const string Consumed = "Consumed";
    public const string Revoked = "Revoked";

    private Invitation(
        Guid id,
        Guid tenantId,
        EmailAddress email,
        string role,
        string tokenHash,
        string tokenSecret,
        DateTimeOffset createdAt,
        DateTimeOffset expiresAt,
        string status)
    {
        Id = id;
        TenantId = tenantId;
        Email = email;
        Role = role;
        TokenHash = tokenHash;
        TokenSecret = tokenSecret;
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
        Status = status;
    }

    public Guid Id { get; }
    public Guid TenantId { get; }
    public EmailAddress Email { get; }
    public string Role { get; }
    public string TokenHash { get; }
    public string TokenSecret { get; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset ExpiresAt { get; }
    public string Status { get; private set; }

    public static bool TryCreate(
        Guid id,
        Guid tenantId,
        EmailAddress email,
        string? role,
        string tokenHash,
        string tokenSecret,
        DateTimeOffset createdAt,
        out Invitation? invitation)
    {
        invitation = null;
        if (!Domain.Role.TryParse(role, out var parsedRole) ||
            string.IsNullOrWhiteSpace(tokenHash) ||
            string.IsNullOrWhiteSpace(tokenSecret))
        {
            return false;
        }

        invitation = new Invitation(
            id,
            tenantId,
            email,
            parsedRole,
            tokenHash,
            tokenSecret,
            createdAt,
            createdAt.Add(Lifetime),
            Pending);
        return true;
    }

    public static Invitation Restore(
        Guid id,
        Guid tenantId,
        EmailAddress email,
        string role,
        string tokenHash,
        string tokenSecret,
        DateTimeOffset createdAt,
        DateTimeOffset expiresAt,
        string status) =>
        new(id, tenantId, email, role, tokenHash, tokenSecret, createdAt, expiresAt, status);

    public bool IsExpired(DateTimeOffset now) => now >= ExpiresAt;

    public bool IsPending(DateTimeOffset now) =>
        Status == Pending && !IsExpired(now);

    public bool CanCopy(DateTimeOffset now) => IsPending(now);

    public bool TryConsume(DateTimeOffset now)
    {
        if (!IsPending(now))
        {
            return false;
        }

        Status = Consumed;
        return true;
    }

    public bool TryRevoke()
    {
        if (Status != Pending)
        {
            return false;
        }

        Status = Revoked;
        return true;
    }
}
