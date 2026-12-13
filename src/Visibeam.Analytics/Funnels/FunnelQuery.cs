using Npgsql;
using Visibeam.Analytics.Conversions;
using Visibeam.Analytics.Querying;
using Visibeam.Domain.Behaviour;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Funnels;

public static class FunnelQuery
{
    public static async Task<FunnelResult> RunAsync(
        TenantSession session, ReportScope scope, SavedReportDefinition funnel, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        var count = funnel.Steps.Count;
        var waits = string.Join(", ", Enumerable.Range(2, count - 1).Select(static step => Median($"wait_{step}")));
        await using var command = sql.Command(
            session, $"select {Counts(count)}, {waits}, {Median("total")} from ({new FunnelSql(funnel, sql).Visitors()}) as visitor");
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return new(
            [.. Enumerable.Range(0, count).Select(step => new FunnelStepResult(reader.GetInt64(step), step == 0 ? null : Seconds(reader, count + step - 1)))],
            Seconds(reader, count + count - 1));
    }

    public static Task<IReadOnlyList<ConversionPoint>> SeriesAsync(
        TenantSession session, ReportScope scope, SavedReportDefinition funnel, BucketUnit unit, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        return ConversionSeries.ReadAsync(session, sql, unit, new FunnelSql(funnel, sql).Visitors(), cancellationToken);
    }

    public static async Task<IReadOnlyList<FunnelBreakdownRow>> BreakdownAsync(
        TenantSession session, ReportScope scope, SavedReportDefinition funnel, FilterField field, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        await using var command = sql.Command(
            session,
            $"""
            select value, {Counts(funnel.Steps.Count)}
            from ({new FunnelSql(funnel, sql, ConversionFields.Expression(field)).Visitors()}) as visitor
            group by 1
            order by 2 desc, 1
            limit {ConversionFields.MostValues}
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<FunnelBreakdownRow>();
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(new(reader.GetString(0), [.. Enumerable.Range(1, funnel.Steps.Count).Select(reader.GetInt64)]));
        }

        return rows;
    }

    private static string Counts(int steps) => string.Join(", ", Enumerable.Range(1, steps).Select(static step => $"count(step_{step})"));

    private static string Median(string interval) =>
        $"percentile_disc(0.5) within group (order by floor(extract(epoch from {interval}))::bigint) filter (where {interval} is not null)";

    private static long? Seconds(NpgsqlDataReader reader, int column) => reader.IsDBNull(column) ? null : reader.GetInt64(column);
}
