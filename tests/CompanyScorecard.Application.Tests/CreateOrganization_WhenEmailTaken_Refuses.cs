using CompanyScorecard.Application.Identity;

namespace CompanyScorecard.Application.Tests;

public class CreateOrganization_WhenEmailTaken_Refuses
{
    [Fact]
    [Trait("Category", "Unit")]
    public async Task CreateOrganization_WhenEmailTaken_Refuses_SecondCreate()
    {
        var store = new InMemoryIdentityStore();
        var handler = new CreateOrganization(store, new FakePasswordHasher(), new FakeTokenIssuer(), new FixedClock());
        var command = new CreateOrganizationCommand("Boreas", "Ada", "ada@example.com", "password1");

        var first = await handler.HandleAsync(command, CancellationToken.None);
        var second = await handler.HandleAsync(command with { OrganizationName = "Other" }, CancellationToken.None);

        Assert.Equal(IdentityOutcome.Success, first.Outcome);
        Assert.Equal(IdentityOutcome.EmailTaken, second.Outcome);
        Assert.Single(store.Organizations);
    }
}
