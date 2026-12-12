using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Querying;

internal sealed class FilterSql(ReportSql sql, string site, string from, string until, Func<string> zone)
{
    private static readonly string _isView = $"inside.kind <> {ReportSql.CustomEvent}";

    private string InRange => $"inside.site_id = {site} and inside.occurred_at >= {from} and inside.occurred_at < {until}";

    public string Build(FilterSet filters)
    {
        var conditions = filters.Fields.Where(static filter => filter.Values.Count > 0).Select(Field).Concat(filters.Properties.Select(Property)).ToArray();
        var matching = conditions.Length == 0 ? "" : $" and ({string.Join(filters.MatchAny ? " or " : " and ", conditions)})";
        return matching + (filters.Segment is { } segment ? Build(segment with { Segment = null, Cohort = null }) : "") + (filters.ExcludeBounces ? $" and {IsNoBounce}" : "") + (filters.Cohort is { } cohort ? $" and {InCohort(cohort)}" : "");
    }

    private string IsNoBounce =>
        $"""
        events.visit_id in (
            select inside.visit_id from events as inside where {InRange}
            group by inside.visit_id
            having count(*) filter (where {_isView}) > 1 or (count(*) filter (where {_isView}) = 1 and count(*) > 1))
        """;

    private string Field(ReportFilter filter) => filter.Field switch
    {
        FilterField.EntryPage => VisitValue(filter, "inside.path", "inside.occurred_at, inside.id"),
        FilterField.ExitPage => VisitValue(filter, "inside.path", "inside.occurred_at desc, inside.id desc"),
        FilterField.Channel => VisitValue(
            filter,
            $"(case when inside.channel = {(short)Channel.Unknown} then {(short)Channel.Direct} else inside.channel end)::text",
            $"(inside.channel = {(short)Channel.Unknown}), inside.occurred_at, inside.id"),
        FilterField.Event => VisitHasEvent(filter),
        _ => TextSql.Condition(FieldSql.Expression(filter.Field), filter.Operator, filter.Values, sql),
    };

    private string VisitValue(ReportFilter filter, string expression, string order) =>
        $"""
        events.visit_id in (
            select visit.visit_id
            from (
                select distinct on (inside.visit_id) inside.visit_id, {expression} as value
                from events as inside where {InRange} and {_isView}
                order by inside.visit_id, {order}
            ) as visit
            where {TextSql.Condition("visit.value", filter.Operator, filter.Values, sql)})
        """;

    private string VisitHasEvent(ReportFilter filter)
    {
        var condition = TextSql.Condition("inside.name", TextSql.Positive(filter.Operator), filter.Values, sql);
        var negation = TextSql.IsNegative(filter.Operator) ? "not " : "";
        return $"events.visit_id {negation}in (select inside.visit_id from events as inside where {InRange} and {condition})";
    }

    private string Property(PropertyFilter filter) => filter.Owner == PropertyOwner.Session
        ? $"""
        events.session_id in (
            select property.session_id from session_properties as property
            where property.site_id = {site} and {PropertySql.Condition(filter, "property", zone(), sql)})
        """
        : $"""
        events.visit_id in (
            select inside.visit_id from event_properties as property
            join events as inside on inside.site_id = property.site_id and inside.occurred_at = property.occurred_at and inside.id = property.event_id
            where property.site_id = {site} and property.occurred_at >= {from} and property.occurred_at < {until}
                and {PropertySql.Condition(filter, "property", zone(), sql)})
        """;

    private string InCohort(CohortFilter cohort)
    {
        var start = sql.Add(cohort.Range.From.UtcDateTime);
        var end = sql.Add(cohort.Range.Until.UtcDateTime);
        var action = cohort.Action.Kind == CohortActionKind.Event ? "events.name" : "events.path";
        var kind = cohort.Action.Kind == CohortActionKind.Event ? $"events.kind = {ReportSql.CustomEvent}" : $"events.kind <> {ReportSql.CustomEvent}";
        var filters = new FilterSql(sql, site, start, end, zone).Build(cohort.Filters with { Cohort = null });
        return $"""
            events.session_id in (
                select events.session_id from events
                where events.site_id = {site} and events.occurred_at >= {start} and events.occurred_at < {end}
                    and {kind} and {action} = {sql.Add(cohort.Action.Value)}{filters})
            """;
    }
}
