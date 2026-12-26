using CompanyScorecard.Application.Identity;
using CompanyScorecard.Domain;

namespace CompanyScorecard.Application.Tests;

public class CreateInvitation_WhenCallerIsNotOwner_Refuses
{
    [Fact]
    [Trait("Category", "Unit")]
    public async Task CreateInvitation_WhenCallerIsNotOwner_Refuses_AndWritesNoInvite()
    {
        var store = new InMemoryIdentityStore();
        EmailAddress.TryCreate("sales@example.com", out var email);
        User.TryCreate(Guid.NewGuid(), Guid.NewGuid(), "Can", email!, "hash:password1", Role.Sales, out var sales);
        store.Users.Add(sales!);
        var tenant = new FakeTenantContext { HasTenant = true, TenantId = sales!.TenantId, UserId = sales.Id, Role = Role.Sales };
        var handler = new CreateInvitation(store, tenant, new FakeTokenIssuer(), new FixedClock());

        var result = await handler.HandleAsync(new CreateInvitationCommand("new@example.com", Role.Viewer), CancellationToken.None);

        Assert.Equal(IdentityOutcome.NotFound, result.Outcome);
        Assert.Empty(store.Invitations);
        Assert.Contains(store.Events, entry => entry.EventType == "AuthorizationViolation");
    }
}
