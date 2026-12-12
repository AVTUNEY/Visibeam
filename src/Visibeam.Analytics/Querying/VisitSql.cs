using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Querying;

internal static class VisitSql
{
    public static string Values(FilterField field, string condition, string table = "inside")
    {
        var noChannel = $"{table}.channel = {(short)Channel.Unknown}";
        var (value, order) = field switch
        {
            FilterField.EntryPage => ($"{table}.path", $"{table}.occurred_at, {table}.id"),
            FilterField.ExitPage => ($"{table}.path", $"{table}.occurred_at desc, {table}.id desc"),
            FilterField.Channel => (
                $"(case when {noChannel} then {(short)Channel.Direct} else {table}.channel end)::text",
                $"({noChannel}), {table}.occurred_at, {table}.id"),
            _ => throw new ArgumentOutOfRangeException(nameof(field), field, "The field does not belong to the visit."),
        };
        return $"""
            select distinct on ({table}.visit_id) {table}.visit_id, {value} as value
            from events as {table}
            where {condition} and {table}.kind <> {ReportSql.CustomEvent}
            order by {table}.visit_id, {order}
            """;
    }

    public static string Events(string inRange) =>
        $"""
        select distinct inside.visit_id, inside.name as value
        from events as inside
        where {inRange} and inside.kind = {ReportSql.CustomEvent}
        """;
}
