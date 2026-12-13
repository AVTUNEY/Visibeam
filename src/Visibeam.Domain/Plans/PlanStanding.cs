namespace Visibeam.Domain.Plans;

public sealed record PlanStanding(Plan Plan, BillingState State, DateTimeOffset? PastDueSince)
{
    public DateTimeOffset? LimitedFrom =>
        Plan.PastDueRule != PastDueRule.KeepWorking && State == BillingState.PastDue ? PastDueSince?.AddDays(Plan.PastDueDays) : null;

    public bool MayAdd(DateTimeOffset now) => LimitedFrom is not { } from || now < from;

    public bool MayOpen(DateTimeOffset now) => MayAdd(now) || Plan.PastDueRule != PastDueRule.NoAccess;
}
