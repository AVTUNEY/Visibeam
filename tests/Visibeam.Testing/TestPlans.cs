using Visibeam.Domain.Plans;
using Visibeam.Storage.Plans;

namespace Visibeam.Testing;

public static class TestPlans
{
    public static async Task<Plan> GiveAsync(this TestDatabase database, TestTenant tenant, PlanOptions options)
    {
        var code = $"plan-{Guid.NewGuid():N}";
        var plan = new PlanCatalogue(new() { Standard = code, Offered = new() { [code] = options } }).Standard;
        var features = string.Join(',', plan.Features.Select(static feature => $"'{feature}'"));
        await database.ExecuteAsync(
            $"""
            insert into plans values (
                '{code}', 9, true, false, {Text(plan.MonthlyEvents)}, {plan.GraceEvents}, {Text(plan.Sites)}, {Text(plan.Members)}, {Text(plan.KeptDays)},
                array[{features}]::text[], {(int)plan.PastDueRule}, {plan.PastDueDays})
            """);
        await database.ExecuteAsync(
            $"""
            insert into workspace_billing (workspace_id, plan, plan_since, state, changed_at)
            values ('{tenant.Access.WorkspaceId}', '{code}', '2000-01-01', 1, now())
            on conflict (workspace_id) do update set plan = excluded.plan
            """);
        return plan;
    }

    public static Task MissPaymentAsync(this TestDatabase database, TestTenant tenant, DateTimeOffset since) => database.ExecuteAsync(
        $"update workspace_billing set state = 2, past_due_since = '{since:O}' where workspace_id = '{tenant.Access.WorkspaceId}'");

    public static Task UseEventsAsync(this TestDatabase database, TestTenant tenant, DateOnly day, long events) => database.ExecuteAsync(
        $"""
        insert into event_usage (workspace_id, day, slot, events) values ('{tenant.Access.WorkspaceId}', '{day:yyyy-MM-dd}', 0, {events})
        on conflict (workspace_id, day, slot) do update set events = event_usage.events + excluded.events
        """);

    private static string Text(long? value) => value?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "null";
}
