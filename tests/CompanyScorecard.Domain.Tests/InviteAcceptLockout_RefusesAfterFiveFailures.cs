using CompanyScorecard.Domain;

namespace CompanyScorecard.Domain.Tests;

public class InviteAcceptLockout_RefusesAfterFiveFailures
{
    [Fact]
    [Trait("Category", "Unit")]
    public void InviteAcceptLockout_RefusesAfterFiveFailures_ForFifteenMinutes()
    {
        var now = new DateTimeOffset(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
        var lockout = InviteAcceptLockout.Start("link:abc");

        for (var i = 0; i < 5; i++)
        {
            Assert.False(lockout.IsLocked(now));
            lockout.RecordFailure(now);
        }

        Assert.True(lockout.IsLocked(now.AddMinutes(14)));
        Assert.False(lockout.IsLocked(now.AddMinutes(15)));
    }
}
