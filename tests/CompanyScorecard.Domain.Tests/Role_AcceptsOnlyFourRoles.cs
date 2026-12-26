using CompanyScorecard.Domain;

namespace CompanyScorecard.Domain.Tests;

public class Role_AcceptsOnlyFourRoles
{
    [Fact]
    [Trait("Category", "Unit")]
    public void Role_AcceptsOnlyFourRoles_AndRejectsUnknown()
    {
        Assert.True(Role.TryParse("Owner", out var owner));
        Assert.Equal(Role.Owner, owner);
        Assert.True(Role.TryParse("Sales", out _));
        Assert.True(Role.TryParse("Finance", out _));
        Assert.True(Role.TryParse("Viewer", out _));
        Assert.False(Role.TryParse("Admin", out _));
        Assert.False(Role.TryParse("", out _));
        Assert.Equal(4, Role.All.Length);
    }
}
