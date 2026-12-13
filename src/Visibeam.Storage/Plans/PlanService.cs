using Microsoft.EntityFrameworkCore;
using Visibeam.Domain.Plans;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;
using Visibeam.Storage.Workspaces;

namespace Visibeam.Storage.Plans;

public sealed class PlanService(TenantSessions sessions, TimeProvider clock)
{
    private const string DaysOfUsage =
        "select day, sum(events)::bigint from event_usage where workspace_id = $1 and day >= $2 group by day";

    public async Task<PlanStanding> StandingAsync(WorkspaceAccess access, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        return await PlanLimits.ReadAsync(session, cancellationToken);
    }

    public async Task<bool> IsClosedAsync(WorkspaceAccess access, CancellationToken cancellationToken) =>
        !(await StandingAsync(new(access.WorkspaceId, "", "", WorkspaceRole.Viewer), cancellationToken)).MayOpen(clock.GetUtcNow());

    public async Task<PlanOverview> ReadAsync(WorkspaceAccess access, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        return new(
            await PlanLimits.ReadAsync(session, cancellationToken),
            await UsageAsync(session, clock.GetUtcNow(), cancellationToken),
            await PlanLimits.Websites(session).CountAsync(cancellationToken),
            await session.Configuration.Memberships.CountAsync(cancellationToken));
    }

    public async Task<PlanProblem> ChooseAsync(WorkspaceAccess access, Plan plan, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        if (await MemberLock.TakeAsync(session, WorkspaceRight.ManageBilling, cancellationToken) is null)
        {
            return PlanProblem.NotAllowed;
        }

        var now = clock.GetUtcNow();
        if (await ApplyAsync(session, plan.Code, now, cancellationToken) is { } fact)
        {
            session.Record(now, fact);
            await session.CommitAsync(cancellationToken);
        }

        return PlanProblem.None;
    }

    public async Task<PlanProblem> MarkPastDueAsync(WorkspaceAccess access, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        if (await MemberLock.TakeAsync(session, WorkspaceRight.ManageBilling, cancellationToken) is null)
        {
            return PlanProblem.NotAllowed;
        }

        if (await session.Configuration.Billing.SingleOrDefaultAsync(cancellationToken) is not { } billing)
        {
            return PlanProblem.NotFound;
        }

        if (billing.State != BillingState.PastDue)
        {
            var now = clock.GetUtcNow();
            (billing.State, billing.PastDueSince, billing.ChangedAt) = (BillingState.PastDue, now, now);
            session.Record(now, new(AuditAction.PaymentOverdue, billing.Plan));
            await session.CommitAsync(cancellationToken);
        }

        return PlanProblem.None;
    }

    internal static async Task<AuditFact?> ApplyAsync(TenantSession session, string code, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var earlier = (await PlanLimits.ReadAsync(session, cancellationToken)).Plan.Code;
        if (await session.Configuration.Billing.SingleOrDefaultAsync(cancellationToken) is not { } billing)
        {
            billing = new() { WorkspaceId = session.Access.WorkspaceId, Plan = code, PlanSince = now };
            session.Configuration.Add(billing);
        }
        else if (billing.Plan == code && billing.State == BillingState.Active)
        {
            return null;
        }

        billing.PlanSince = earlier == code ? billing.PlanSince : now;
        (billing.Plan, billing.State, billing.PastDueSince, billing.ChangedAt) = (code, BillingState.Active, null, now);
        return earlier == code ? new(AuditAction.PaymentReceived, code) : new(AuditAction.PlanChanged, null, earlier, code);
    }

    internal static async Task<EventUsage> UsageAsync(TenantSession session, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var month = new DateOnly(today.Year, today.Month, 1);
        var week = today.AddDays(-EventUsage.LongestAverage);
        var days = new Dictionary<DateOnly, long>();
        await using (var command = session.Command(DaysOfUsage))
        {
            command.Parameters.Add(new() { Value = session.Access.WorkspaceId });
            command.Parameters.Add(new() { Value = week < month ? week : month });
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                days[reader.GetFieldValue<DateOnly>(0)] = reader.GetInt64(1);
            }
        }

        await using var first = session.Command("select min(day) from event_usage where workspace_id = $1");
        first.Parameters.Add(new() { Value = session.Access.WorkspaceId });
        return new(today, await first.ExecuteScalarAsync(cancellationToken) is DateOnly since ? since : null, days);
    }
}
