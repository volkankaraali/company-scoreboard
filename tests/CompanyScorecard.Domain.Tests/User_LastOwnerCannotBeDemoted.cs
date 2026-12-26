using CompanyScorecard.Domain;

namespace CompanyScorecard.Domain.Tests;

public class User_LastOwnerCannotBeDemoted
{
    [Fact]
    [Trait("Category", "Unit")]
    public void User_LastOwnerCannotBeDemoted_WhenOnlyOneOwnerRemains()
    {
        EmailAddress.TryCreate("ada@example.com", out var email);
        Assert.True(User.TryCreateOwner(Guid.NewGuid(), Guid.NewGuid(), "Ada", email!, "hash", out var owner));

        Assert.False(owner!.TryChangeRole(Role.Viewer, ownerCount: 1, out _));
        Assert.True(owner.TryChangeRole(Role.Viewer, ownerCount: 2, out var demoted));
        Assert.Equal(Role.Viewer, demoted!.Role);
    }
}
