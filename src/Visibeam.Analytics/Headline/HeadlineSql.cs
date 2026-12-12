using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Headline;

internal static class HeadlineSql
{
    public const string Columns = "visitors, visits, views, bounces, seconds";

    public const string VisitCounts = "views > 0";

    public static string OfVisit { get; } =
        $"""
        count(*) filter (where events.kind <> {ReportSql.CustomEvent}) as views,
            count(*) filter (where events.kind = {ReportSql.CustomEvent}) as customs,
            min(events.occurred_at) as started_at,
            max(events.occurred_at) as ended_at
        """;

    public static string Totals(FilterSet filters) =>
        $"""
        count(distinct session_id) as visitors,
            count(*) as visits,
            coalesce(sum(views), 0)::bigint as views,
            {(filters.ExcludeBounces ? "0::bigint" : "count(*) filter (where views = 1 and customs = 0)")} as bounces,
            coalesce(sum(floor(extract(epoch from ended_at - started_at))), 0)::bigint as seconds
        """;

    public static HeadlineResult Read(Npgsql.NpgsqlDataReader reader, int first) => new(
        reader.GetInt64(first), reader.GetInt64(first + 1), reader.GetInt64(first + 2), reader.GetInt64(first + 3), reader.GetInt64(first + 4));
}
