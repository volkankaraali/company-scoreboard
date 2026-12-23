namespace CompanyScorecard.Domain;

public sealed class Organization
{
    public const int NameMinLength = 1;
    public const int NameMaxLength = 80;

    private Organization(Guid id, string name)
    {
        Id = id;
        Name = name;
    }

    public Guid Id { get; }
    public string Name { get; }

    public static bool TryCreate(Guid id, string? name, out Organization? organization)
    {
        organization = null;
        var trimmed = name?.Trim() ?? string.Empty;
        if (trimmed.Length < NameMinLength || trimmed.Length > NameMaxLength)
        {
            return false;
        }

        organization = new Organization(id, trimmed);
        return true;
    }
}
