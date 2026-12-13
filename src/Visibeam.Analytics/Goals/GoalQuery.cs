using Visibeam.Analytics.Conversions;
using Visibeam.Analytics.Querying;
using Visibeam.Domain.Behaviour;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Goals;

public static class GoalQuery
{
    public static async Task<GoalResult> RunAsync(TenantSession session, ReportScope scope, ReportStep goal, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        await using var command = sql.Command(
            session,
            $"""
            select count(*), count(converted_at), coalesce(sum(completions), 0)::bigint,
                percentile_disc(0.5) within group (order by floor(extract(epoch from converted_at - entered_at))::bigint) filter (where converted_at is not null)
            from ({Visitors(goal, sql)}) as visitor
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return new(reader.GetInt64(0), reader.GetInt64(1), reader.GetInt64(2), reader.IsDBNull(3) ? null : reader.GetInt64(3));
    }

    public static Task<IReadOnlyList<ConversionPoint>> SeriesAsync(
        TenantSession session, ReportScope scope, ReportStep goal, BucketUnit unit, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        return ConversionSeries.ReadAsync(session, sql, unit, Visitors(goal, sql), cancellationToken);
    }

    public static async Task<IReadOnlyList<GoalBreakdownRow>> BreakdownAsync(
        TenantSession session, ReportScope scope, ReportStep goal, FilterField field, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        var value = $", (array_agg({ConversionFields.Expression(field)} order by events.occurred_at, events.id))[1] as value";
        await using var command = sql.Command(
            session,
            $"""
            select value, count(*), count(converted_at)
            from ({Visitors(goal, sql, value)}) as visitor
            group by 1
            order by 2 desc, 1
            limit {ConversionFields.MostValues}
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<GoalBreakdownRow>();
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(new(reader.GetString(0), reader.GetInt64(1), reader.GetInt64(2)));
        }

        return rows;
    }

    private static string Visitors(ReportStep goal, ReportSql sql, string extra = "")
    {
        var reached = StepSql.Condition(goal, sql);
        return $"""
            select events.session_id, min(events.occurred_at) as entered_at,
                min(events.occurred_at) filter (where {reached}) as converted_at,
                count(*) filter (where {reached}) as completions{extra}
            from events
            where {sql.Matching}
            group by events.session_id
            """;
    }
}
