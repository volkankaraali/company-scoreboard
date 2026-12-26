namespace CompanyScorecard.Domain;

public sealed class User
{
    public const int NameMinLength = 1;
    public const int NameMaxLength = 80;
    public const int PasswordMinLength = 8;
    public const string OwnerRole = "Owner";

    private User(Guid id, Guid tenantId, string name, EmailAddress email, string passwordHash, string role)
    {
        Id = id;
        TenantId = tenantId;
        Name = name;
        Email = email;
        PasswordHash = passwordHash;
        Role = role;
    }

    public Guid Id { get; }
    public Guid TenantId { get; }
    public string Name { get; }
    public EmailAddress Email { get; }
    public string PasswordHash { get; }
    public string Role { get; }

    public static bool TryCreateOwner(
        Guid id,
        Guid tenantId,
        string? name,
        EmailAddress email,
        string passwordHash,
        out User? user) =>
        TryCreate(id, tenantId, name, email, passwordHash, OwnerRole, out user);

    public static bool TryCreate(
        Guid id,
        Guid tenantId,
        string? name,
        EmailAddress email,
        string passwordHash,
        string? role,
        out User? user)
    {
        user = null;
        var trimmed = name?.Trim() ?? string.Empty;
        if (trimmed.Length < NameMinLength || trimmed.Length > NameMaxLength)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(passwordHash) || !Domain.Role.TryParse(role, out var parsedRole))
        {
            return false;
        }

        user = new User(id, tenantId, trimmed, email, passwordHash, parsedRole);
        return true;
    }

    public static bool TryRestore(
        Guid id,
        Guid tenantId,
        string? name,
        EmailAddress email,
        string passwordHash,
        string? role,
        out User? user) =>
        TryCreate(id, tenantId, name, email, passwordHash, role, out user);

    public bool TryChangeRole(string? newRole, int ownerCount, out User? updated)
    {
        updated = null;
        if (!Domain.Role.TryParse(newRole, out var parsedRole))
        {
            return false;
        }

        if (Domain.Role.IsOwner(Role) && !Domain.Role.IsOwner(parsedRole) && ownerCount <= 1)
        {
            return false;
        }

        updated = new User(Id, TenantId, Name, Email, PasswordHash, parsedRole);
        return true;
    }

    public static bool IsPasswordLongEnough(string? password) =>
        password is not null && password.Length >= PasswordMinLength;
}
