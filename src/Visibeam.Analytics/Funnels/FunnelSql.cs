using Visibeam.Analytics.Conversions;
using Visibeam.Analytics.Querying;
using Visibeam.Domain.Behaviour;

namespace Visibeam.Analytics.Funnels;

internal sealed class FunnelSql(SavedReportDefinition funnel, ReportSql sql, string value = "''")
{
    private const string InOrder = "partition by session_id order by occurred_at, id";

    private readonly string _window = sql.Add(TimeSpan.FromMinutes(funnel.WindowMinutes));
    private readonly string[] _conditions = [.. funnel.Steps.Select(step => StepSql.Condition(step, sql))];

    public string Visitors()
    {
        var from = Actions();
        for (var step = 2; step <= funnel.Steps.Count; step++)
        {
            from = Reach(step, from);
        }

        var steps = string.Join(", ", Enumerable.Range(1, funnel.Steps.Count).Select(static step => $"min(reached_{step}) as step_{step}"));
        var waits = string.Join(", ", Enumerable.Range(2, funnel.Steps.Count - 1).Select(static step => $"min(reached_{step} - left_{step}) as wait_{step}"));
        return $"""
            select session_id, {steps}, {waits}, min(reached_1) as entered_at, min(reached_{funnel.Steps.Count}) as converted_at,
                min(reached_{funnel.Steps.Count} - began_{funnel.Steps.Count}) as total,
                (array_agg(value order by occurred_at, id) filter (where reached_1 is not null))[1] as value
            from ({from}) as action
            group by session_id
            having min(reached_1) is not null
            """;
    }

    private string Actions()
    {
        var matches = string.Join(", ", _conditions.Skip(1).Select(static (condition, index) => $"({condition}) as is_{index + 2}"));
        var entry = $"({_conditions[0]}{sql.Filters})";
        var wanted = funnel.IsStrict
            ? $"events.session_id in (select events.session_id from events where {sql.InRange} and {entry})"
            : $"({entry} or {string.Join(" or ", _conditions.Skip(1).Select(static condition => $"({condition})"))})";
        return $"""
            select session_id, occurred_at, id, value, {string.Join(", ", Enumerable.Range(2, funnel.Steps.Count - 1).Select(static step => $"is_{step}"))},
                case when is_1 then occurred_at end as reached_1, case when is_1 then occurred_at end as began_1
            from (
                select events.session_id, events.occurred_at, events.id, {value} as value, {entry} as is_1, {matches}
                from events
                where {sql.InRange} and {wanted}
            ) as candidate
            """;
    }

    private string Reach(int step, string from)
    {
        var before = step - 1;
        var (last, frame) = funnel.IsStrict ? ("lag", "") : ("max", " rows between unbounded preceding and 1 preceding");
        return $"""
            select *, case when arrived_{step} then occurred_at end as reached_{step}, case when arrived_{step} then start_{step} end as began_{step}
            from (
                select *, is_{step} and left_{step} >= occurred_at - {_window} as arrived_{step}
                from (
                    select *, {last}(reached_{before}) over ({InOrder}{frame}) as left_{step}, {last}(began_{before}) over ({InOrder}{frame}) as start_{step}
                    from ({from}) as step_{before}
                ) as preceded_{step}
            ) as checked_{step}
            """;
    }
}
