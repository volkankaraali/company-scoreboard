namespace CompanyScorecard.Domain;

public sealed class EmailAddress : IEquatable<EmailAddress>
{
    private EmailAddress(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static bool TryCreate(string? raw, out EmailAddress? email)
    {
        email = null;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        var normalized = raw.Trim().ToLowerInvariant();
        var at = normalized.IndexOf('@');
        if (at <= 0 || at != normalized.LastIndexOf('@') || at == normalized.Length - 1)
        {
            return false;
        }

        var local = normalized[..at];
        var domain = normalized[(at + 1)..];
        if (local.Contains(' ') || domain.Contains(' ') || !domain.Contains('.'))
        {
            return false;
        }

        email = new EmailAddress(normalized);
        return true;
    }

    public bool Equals(EmailAddress? other) =>
        other is not null && string.Equals(Value, other.Value, StringComparison.Ordinal);

    public override bool Equals(object? obj) => obj is EmailAddress other && Equals(other);

    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Value);

    public override string ToString() => Value;
}
