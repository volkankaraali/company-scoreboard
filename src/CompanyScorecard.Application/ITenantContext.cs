namespace CompanyScorecard.Application;

public interface ITenantContext
{
    bool HasTenant { get; }
    Guid TenantId { get; }
    Guid UserId { get; }
    string Role { get; }
}
