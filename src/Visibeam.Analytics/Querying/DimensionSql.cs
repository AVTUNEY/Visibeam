using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Querying;

internal sealed record DimensionSql(string Value, string Join = "")
{
    public static DimensionSql For(FilterField field, ReportSql sql, int position)
    {
        var table = $"dimension{position}";
        return field switch
        {
            FilterField.EntryPage or FilterField.ExitPage => OfVisit(table, VisitSql.Values(field, sql.InsideRange)),
            FilterField.Channel => OfVisit(table, VisitSql.Values(field, sql.Matching, "events")),
            FilterField.Event => OfVisit(table, VisitSql.Events(sql.InsideRange)),
            FilterField.DistinctId => new(
                $"coalesce({table}.distinct_id, '')",
                $"left join sessions as {table} on {table}.site_id = events.site_id and {table}.id = events.session_id"),
            _ => new($"coalesce({FieldSql.Expression(field)}, '')"),
        };
    }

    private static DimensionSql OfVisit(string table, string values) =>
        new($"coalesce({table}.value, '')", $"left join ({values}) as {table} on {table}.visit_id = events.visit_id");
}
