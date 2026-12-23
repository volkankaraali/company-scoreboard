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
        out User? user)
    {
        user = null;
        var trimmed = name?.Trim() ?? string.Empty;
        if (trimmed.Length < NameMinLength || trimmed.Length > NameMaxLength)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            return false;
        }

        user = new User(id, tenantId, trimmed, email, passwordHash, OwnerRole);
        return true;
    }

    public static bool IsPasswordLongEnough(string? password) =>
        password is not null && password.Length >= PasswordMinLength;
}
