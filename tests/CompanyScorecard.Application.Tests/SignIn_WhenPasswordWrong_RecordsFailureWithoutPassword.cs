using CompanyScorecard.Application.Identity;

namespace CompanyScorecard.Application.Tests;

public class SignIn_WhenPasswordWrong_RecordsFailureWithoutPassword
{
    [Fact]
    [Trait("Category", "Unit")]
    public async Task SignIn_WhenPasswordWrong_RecordsFailureWithoutPassword_InEventLog()
    {
        var store = new InMemoryIdentityStore();
        var hasher = new FakePasswordHasher();
        var tokens = new FakeTokenIssuer();
        var clock = new FixedClock();
        var create = new CreateOrganization(store, hasher, tokens, clock);
        await create.HandleAsync(new CreateOrganizationCommand("Boreas", "Ada", "ada@example.com", "password1"), CancellationToken.None);

        var signIn = new SignIn(store, hasher, tokens, clock);
        var result = await signIn.HandleAsync(new SignInCommand("ada@example.com", "wrong-password"), CancellationToken.None);

        Assert.Equal(IdentityOutcome.SignInFailed, result.Outcome);
        var failure = Assert.Single(store.Events);
        Assert.Equal("SignInFailed", failure.EventType);
        Assert.DoesNotContain("wrong-password", failure.Detail, StringComparison.Ordinal);
        Assert.DoesNotContain("password1", failure.Detail, StringComparison.Ordinal);
        Assert.DoesNotContain("wrong-password", failure.Actor, StringComparison.Ordinal);
    }
}
