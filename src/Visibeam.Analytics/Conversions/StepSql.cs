using Visibeam.Analytics.Querying;
using Visibeam.Domain.Behaviour;
using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Conversions;

internal static class StepSql
{
    public static string Condition(ReportStep step, ReportSql sql)
    {
        var (column, kind) = step.Kind == CohortActionKind.Event
            ? ("events.name", $"events.kind = {ReportSql.CustomEvent}")
            : ("events.path", $"events.kind <> {ReportSql.CustomEvent}");
        return $"{kind} and {TextSql.Wildcard(column, step.Value, sql)}{string.Concat(step.ToConditions().Select(condition => Property(condition, sql)))}";
    }

    private static string Property(PropertyFilter condition, ReportSql sql) =>
        $"""
         and exists (
            select 1 from event_properties as property
            where property.site_id = events.site_id and property.occurred_at = events.occurred_at and property.event_id = events.id
                and {PropertySql.Condition(condition, "property", sql.Zone, sql)})
        """;
}
