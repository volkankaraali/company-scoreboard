using CompanyScorecard.Domain;

namespace CompanyScorecard.Domain.Tests;

public class EmailAddress_IgnoresLetterCase
{
    [Fact]
    [Trait("Category", "Unit")]
    public void EmailAddress_IgnoresLetterCase_WhenCompared()
    {
        Assert.True(EmailAddress.TryCreate("Owner@Example.COM", out var left));
        Assert.True(EmailAddress.TryCreate("  owner@example.com  ", out var right));

        Assert.Equal(left, right);
        Assert.Equal("owner@example.com", left!.Value);
    }
}
