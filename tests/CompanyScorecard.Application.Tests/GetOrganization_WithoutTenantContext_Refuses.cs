using CompanyScorecard.Application.Identity;

namespace CompanyScorecard.Application.Tests;

public class GetOrganization_WithoutTenantContext_Refuses
{
    [Fact]
    [Trait("Category", "Unit")]
    public async Task GetOrganization_WithoutTenantContext_Refuses_TheQuery()
    {
        var store = new InMemoryIdentityStore();
        var tenant = new FakeTenantContext { HasTenant = false };
        var handler = new GetOrganization(store, tenant);

        var result = await handler.HandleAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Equal(IdentityOutcome.MissingTenant, result.Outcome);
        Assert.Null(result.Value);
    }
}
