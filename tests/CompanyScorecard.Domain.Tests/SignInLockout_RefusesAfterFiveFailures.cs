using CompanyScorecard.Domain;

namespace CompanyScorecard.Domain.Tests;

public class SignInLockout_RefusesAfterFiveFailures
{
    [Fact]
    [Trait("Category", "Unit")]
    public void SignInLockout_RefusesAfterFiveFailures_ForFifteenMinutes()
    {
        var now = new DateTimeOffset(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);
        var lockout = SignInLockout.Start("owner@example.com");

        for (var i = 0; i < 5; i++)
        {
            Assert.False(lockout.IsLocked(now));
            lockout.RecordFailure(now);
        }

        Assert.True(lockout.IsLocked(now.AddMinutes(14)));
        Assert.False(lockout.IsLocked(now.AddMinutes(15)));
    }
}
