using CompanyScorecard.Domain;

namespace CompanyScorecard.Domain.Tests;

public class Invitation_ExpiresAfterSevenDays
{
    [Fact]
    [Trait("Category", "Unit")]
    public void Invitation_ExpiresAfterSevenDays_AndCannotBeCopied()
    {
        EmailAddress.TryCreate("sales@example.com", out var email);
        var created = new DateTimeOffset(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);
        Assert.True(Invitation.TryCreate(
            Guid.NewGuid(),
            Guid.NewGuid(),
            email!,
            Role.Sales,
            "hash",
            "secret",
            created,
            out var invitation));

        Assert.True(invitation!.IsPending(created.AddDays(7).AddTicks(-1)));
        Assert.True(invitation.CanCopy(created.AddDays(6)));
        Assert.True(invitation.IsExpired(created.AddDays(7)));
        Assert.False(invitation.IsPending(created.AddDays(7)));
        Assert.False(invitation.CanCopy(created.AddDays(7)));
    }
}
