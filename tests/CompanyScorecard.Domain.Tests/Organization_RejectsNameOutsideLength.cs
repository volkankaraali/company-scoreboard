using CompanyScorecard.Domain;

namespace CompanyScorecard.Domain.Tests;

public class Organization_RejectsNameOutsideLength
{
    [Fact]
    [Trait("Category", "Unit")]
    public void Organization_RejectsNameOutsideLength_WhenEmptyOrTooLong()
    {
        Assert.False(Organization.TryCreate(Guid.NewGuid(), "   ", out _));
        Assert.False(Organization.TryCreate(Guid.NewGuid(), new string('a', 81), out _));
        Assert.True(Organization.TryCreate(Guid.NewGuid(), "  Boreas  ", out var organization));
        Assert.Equal("Boreas", organization!.Name);
    }
}
