using Visibeam.Domain.Plans;

namespace Visibeam.Domain.Tests.Plans;

public sealed class PlanStandingTests
{
    private static readonly DateTimeOffset _missed = new(2026, 4, 1, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(PastDueRule.KeepWorking, 13, true, true)]
    [InlineData(PastDueRule.KeepWorking, 400, true, true)]
    [InlineData(PastDueRule.NothingNew, 13, true, true)]
    [InlineData(PastDueRule.NothingNew, 14, false, true)]
    [InlineData(PastDueRule.NoAccess, 13, true, true)]
    [InlineData(PastDueRule.NoAccess, 14, false, false)]
    public void PastDue_LimitsWhatThePlanSaysAfterItsDays(PastDueRule rule, int daysLater, bool mayAdd, bool mayOpen)
    {
        var standing = new PlanStanding(new("paid") { PastDueRule = rule, PastDueDays = 14 }, BillingState.PastDue, _missed);

        Assert.Equal((mayAdd, mayOpen), (standing.MayAdd(_missed.AddDays(daysLater)), standing.MayOpen(_missed.AddDays(daysLater))));
        Assert.True((standing with { State = BillingState.Active, PastDueSince = null }).MayOpen(_missed.AddYears(1)));
    }
}
