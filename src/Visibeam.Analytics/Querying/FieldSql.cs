using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Querying;

internal static class FieldSql
{
    public static string Expression(FilterField field) => field switch
    {
        FilterField.Path => "events.path",
        FilterField.Title => "events.title",
        FilterField.Query => "events.query",
        FilterField.Referrer => "events.referrer_domain",
        FilterField.Hostname => "events.hostname",
        FilterField.Tag => "events.tag",
        FilterField.CampaignSource => "events.utm_source",
        FilterField.CampaignMedium => "events.utm_medium",
        FilterField.CampaignName => "events.utm_campaign",
        FilterField.CampaignContent => "events.utm_content",
        FilterField.CampaignTerm => "events.utm_term",
        FilterField.Browser => "events.browser",
        FilterField.OperatingSystem => "events.operating_system",
        FilterField.Device => "events.device",
        FilterField.Screen => "events.screen",
        FilterField.Language => "lower(left(events.language, 2))",
        FilterField.Country => "events.country",
        FilterField.Region => "events.region",
        FilterField.City => "events.city",
        FilterField.DistinctId =>
            "(select sessions.distinct_id from sessions where sessions.site_id = events.site_id and sessions.id = events.session_id)",
        _ => throw new ArgumentOutOfRangeException(nameof(field), field, "The field has no column."),
    };
}
