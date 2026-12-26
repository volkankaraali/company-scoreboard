using CompanyScorecard.Application.Identity;

namespace CompanyScorecard.Application.Tests;

public class GetInvitation_WhenPreviewGuessed_LocksAfterFiveFailures
{
    [Fact]
    [Trait("Category", "Unit")]
    public async Task GetInvitation_WhenPreviewGuessed_LocksAfterFiveFailures_WithoutOrganizationDetail()
    {
        var store = new InMemoryIdentityStore();
        var handler = new GetInvitation(store, new FakeTokenIssuer(), new FixedClock());

        IdentityResult<InvitationPreview>? fifth = null;
        IdentityResult<InvitationPreview>? sixth = null;
        for (var i = 0; i < 6; i++)
        {
            var result = await handler.HandleAsync("guess-preview-token", "127.0.0.1", CancellationToken.None);
            if (i == 4)
            {
                fifth = result;
            }

            if (i == 5)
            {
                sixth = result;
            }
        }

        Assert.Equal(IdentityOutcome.NotFound, fifth?.Outcome);
        Assert.Null(fifth?.Value);
        Assert.Equal(IdentityOutcome.RateLimited, sixth?.Outcome);
        Assert.Null(sixth?.Value);
        Assert.Empty(store.Users);
        Assert.Equal(6, store.Events.Count(entry => entry.EventType == "InvitationActionRefused"));
        Assert.DoesNotContain(store.Events, entry => entry.Detail.Contains("guess-preview-token", StringComparison.Ordinal));
    }
}
