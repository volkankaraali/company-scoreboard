using CompanyScorecard.Application.Identity;

namespace CompanyScorecard.Application.Tests;

public class ListMembers_WithoutTenantContext_Refuses
{
    [Fact]
    [Trait("Category", "Unit")]
    public async Task ListMembers_WithoutTenantContext_Refuses_TheQuery()
    {
        var store = new InMemoryIdentityStore();
        var tenant = new FakeTenantContext { HasTenant = false };
        var handler = new ListMembers(store, tenant, new FixedClock());

        var result = await handler.HandleAsync(CancellationToken.None);

        Assert.Equal(IdentityOutcome.MissingTenant, result.Outcome);
        Assert.Null(result.Value);
    }
}
