using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Properties;

internal static class PropertySource
{
    private const string Values = "property.key, property.kind, property.text_value, property.number_value, property.date_value";

    public static string For(PropertySubject subject, ReportSql sql) => subject.Owner == PropertyOwner.Event ? Events(subject.EventName, sql) : Sessions(sql);

    public static string Only(PropertyKey key, ReportSql sql) => $"property.key = {sql.Add(key.Name)} and property.kind = {(short)key.Kind}";

    private static string Events(string? name, ReportSql sql) =>
        $"""
        (
            select property.event_id as holder, events.session_id, events.occurred_at as at, events.name, events.path, {Values}
            from events
            join event_properties as property
                on property.site_id = events.site_id and property.occurred_at = events.occurred_at and property.event_id = events.id
            where {sql.Matching} and events.kind = {ReportSql.CustomEvent}{(name is null ? "" : $" and events.name = {sql.Add(name)}")}
                and property.site_id = {sql.Site} and property.occurred_at >= {sql.From} and property.occurred_at < {sql.Until}
        ) as property
        """;

    private static string Sessions(ReportSql sql) =>
        $"""
        (
            select property.session_id as holder, property.session_id, visitor.at, null::text as name, null::text as path, {Values}
            from session_properties as property
            join (
                select events.session_id, min(events.occurred_at) as at from events where {sql.Matching} group by events.session_id
            ) as visitor on visitor.session_id = property.session_id
            where property.site_id = {sql.Site}
        ) as property
        """;
}
