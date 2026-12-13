using Microsoft.EntityFrameworkCore;
using Visibeam.Domain.Plans;
using Visibeam.Domain.Sites;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;
using Visibeam.Storage.Workspaces;

namespace Visibeam.Storage.Plans;

internal static class PlanLimits
{
    public static async Task<PlanStanding> ReadAsync(TenantSession session, CancellationToken cancellationToken)
    {
        var workspaceId = session.Access.WorkspaceId;
        var plan = await session.Configuration.Plans.FromSql($"select * from plan_of({workspaceId})").AsNoTracking().SingleAsync(cancellationToken);
        var billing = await session.Configuration.Billing.AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        return new(plan.ToPlan(), billing?.State ?? BillingState.Active, billing?.PastDueSince);
    }

    public static async Task<PlanProblem> CheckPaymentAsync(TenantSession session, DateTimeOffset now, CancellationToken cancellationToken) =>
        (await ReadAsync(session, cancellationToken)).MayAdd(now) ? PlanProblem.None : PlanProblem.PaymentOverdue;

    public static async Task<PlanProblem> CheckSiteAsync(TenantSession session, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (await MemberLock.TakeAsync(session, cancellationToken) is null)
        {
            return PlanProblem.NotAllowed;
        }

        var standing = await ReadAsync(session, cancellationToken);
        return !standing.MayAdd(now) ? PlanProblem.PaymentOverdue
            : standing.Plan.AllowsSites(await Websites(session).CountAsync(cancellationToken)) ? PlanProblem.None
            : PlanProblem.LimitReached;
    }

    public static async Task<PlanProblem> CheckMemberAsync(TenantSession session, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var standing = await ReadAsync(session, cancellationToken);
        return !standing.MayAdd(now) ? PlanProblem.PaymentOverdue
            : standing.Plan.AllowsMembers(await session.Configuration.Memberships.CountAsync(cancellationToken)) ? PlanProblem.None
            : PlanProblem.LimitReached;
    }

    public static IQueryable<Site> Websites(TenantSession session) =>
        session.Configuration.Sites.Where(site => site.Kind == SiteKind.Website && site.WorkspaceId == session.Access.WorkspaceId);
}
