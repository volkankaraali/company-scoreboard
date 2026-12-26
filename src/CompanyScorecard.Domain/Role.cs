namespace CompanyScorecard.Domain;

public static class Role
{
    public const string Owner = "Owner";
    public const string Sales = "Sales";
    public const string Finance = "Finance";
    public const string Viewer = "Viewer";

    public static readonly string[] All = [Owner, Sales, Finance, Viewer];

    public static bool TryParse(string? raw, out string role)
    {
        role = raw?.Trim() ?? string.Empty;
        return role is Owner or Sales or Finance or Viewer;
    }

    public static bool IsOwner(string? role) =>
        string.Equals(role, Owner, StringComparison.Ordinal);
}
