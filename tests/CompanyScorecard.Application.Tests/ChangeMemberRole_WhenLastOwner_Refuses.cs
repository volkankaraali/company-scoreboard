using CompanyScorecard.Application.Identity;
using CompanyScorecard.Domain;

namespace CompanyScorecard.Application.Tests;

public class ChangeMemberRole_WhenLastOwner_Refuses
{
    [Fact]
    [Trait("Category", "Unit")]
    public async Task ChangeMemberRole_WhenLastOwner_Refuses_AndKeepsOwner()
    {
        var store = new InMemoryIdentityStore();
        var tenantId = Guid.NewGuid();
        EmailAddress.TryCreate("ada@example.com", out var email);
        User.TryCreateOwner(Guid.NewGuid(), tenantId, "Ada", email!, "hash:password1", out var owner);
        store.Users.Add(owner!);
        store.TenantFilter = tenantId;
        var tenant = new FakeTenantContext { HasTenant = true, TenantId = tenantId, UserId = owner!.Id, Role = Role.Owner };
        var handler = new ChangeMemberRole(store, tenant, new FixedClock());

        var result = await handler.HandleAsync(new ChangeMemberRoleCommand(owner.Id, Role.Viewer), CancellationToken.None);

        Assert.Equal(IdentityOutcome.LastOwner, result.Outcome);
        Assert.Equal(Role.Owner, store.Users.Single().Role);
    }
}
