using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Querying;

internal static class VisitSql
{
    private static readonly string _noChannel = $"inside.channel = {(short)Channel.Unknown}";

    public static string Values(FilterField field, string inRange)
    {
        var (value, order) = field switch
        {
            FilterField.EntryPage => ("inside.path", "inside.occurred_at, inside.id"),
            FilterField.ExitPage => ("inside.path", "inside.occurred_at desc, inside.id desc"),
            FilterField.Channel => (
                $"(case when {_noChannel} then {(short)Channel.Direct} else inside.channel end)::text",
                $"({_noChannel}), inside.occurred_at, inside.id"),
            _ => throw new ArgumentOutOfRangeException(nameof(field), field, "The field does not belong to the visit."),
        };
        return $"""
            select distinct on (inside.visit_id) inside.visit_id, {value} as value
            from events as inside
            where {inRange} and inside.kind <> {ReportSql.CustomEvent}
            order by inside.visit_id, {order}
            """;
    }

    public static string Events(string inRange) =>
        $"""
        select distinct inside.visit_id, inside.name as value
        from events as inside
        where {inRange} and inside.kind = {ReportSql.CustomEvent}
        """;
}
