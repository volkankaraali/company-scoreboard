using CompanyScorecard.Application.Identity;

namespace CompanyScorecard.Application.Tests;

public class AcceptInvitation_WhenLinkInvalid_RefusesWithoutDetail
{
    [Fact]
    [Trait("Category", "Unit")]
    public async Task AcceptInvitation_WhenLinkInvalid_RefusesWithoutDetail_AndCreatesNoUser()
    {
        var store = new InMemoryIdentityStore();
        var handler = new AcceptInvitation(store, new FakePasswordHasher(), new FakeTokenIssuer(), new FixedClock());

        var result = await handler.HandleAsync(
            new AcceptInvitationCommand("unknown-token", "Ada", "password1", "127.0.0.1"),
            CancellationToken.None);

        Assert.Equal(IdentityOutcome.NotFound, result.Outcome);
        Assert.Null(result.Value);
        Assert.Empty(store.Users);
    }
}
