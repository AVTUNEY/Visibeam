using Npgsql;
using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Explaining;

public static class MovementQuery
{
    private const int MostValues = 50;

    public static async Task<Movement> TotalAsync(TenantSession session, ReportScope scope, DateRange before, CancellationToken cancellationToken)
    {
        var rows = await RunAsync(session, scope, before, null, HeadlineMetric.Visitors, cancellationToken);
        return rows.Count == 0 ? new("", default, default) : rows[0];
    }

    public static async Task<IReadOnlyList<Movement>> RunAsync(
        TenantSession session, ReportScope scope, DateRange before, FilterField? field, HeadlineMetric metric, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        var column = metric == HeadlineMetric.Views ? "views" : "visitors";
        await using var command = sql.Command(
            session,
            $"""
            with later as ({Counted(sql, field)}),
            earlier as ({Counted(sql.Beside(scope with { Range = before }), field)})
            select value, coalesce(later.visitors, 0), coalesce(later.views, 0), coalesce(later.squares, 0),
                coalesce(earlier.visitors, 0), coalesce(earlier.views, 0), coalesce(earlier.squares, 0)
            from later full join earlier using (value)
            order by abs(coalesce(later.{column}, 0) - coalesce(earlier.{column}, 0)) desc, value
            limit {sql.Add(MostValues)}
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<Movement>();
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(new(reader.GetString(0), Count(reader, 1), Count(reader, 4)));
        }

        return rows;
    }

    private static string Counted(ReportSql sql, FilterField? field)
    {
        var dimension = field is { } known ? DimensionSql.For(known, sql, 0) : new("''");
        var isKnown = field is null ? "" : $" and {dimension.Value} <> ''";
        return $"""
            select value, count(*) as visitors, sum(views)::bigint as views, sum(views * views)::bigint as squares
            from (
                select {dimension.Value} as value, events.session_id, count(*) as views
                from events {dimension.Join}
                where {sql.Matching} and events.kind <> {ReportSql.CustomEvent}{isKnown}
                group by 1, 2
            ) as visitor
            group by 1
            """;
    }

    private static PeriodCount Count(NpgsqlDataReader reader, int first) => new(reader.GetInt64(first), reader.GetInt64(first + 1), reader.GetInt64(first + 2));
}
