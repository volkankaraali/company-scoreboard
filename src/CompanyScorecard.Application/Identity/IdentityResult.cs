namespace CompanyScorecard.Application.Identity;

public enum IdentityOutcome
{
    Success,
    InvalidInput,
    EmailTaken,
    SignInFailed,
    Unauthorized,
    NotFound,
    MissingTenant,
}

public sealed record SessionTokens(string AccessToken, DateTimeOffset AccessExpiresAt, string RefreshToken, Guid UserId, Guid TenantId, string OrganizationName);

public sealed record OrganizationView(Guid Id, string Name);

public sealed record IdentityResult<T>(IdentityOutcome Outcome, T? Value)
{
    public static IdentityResult<T> Ok(T value) => new(IdentityOutcome.Success, value);
    public static IdentityResult<T> Fail(IdentityOutcome outcome) => new(outcome, default);
}
