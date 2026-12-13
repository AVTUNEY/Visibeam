using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Querying;

internal static class FieldSql
{
    public static string Expression(FilterField field, string table = "events") => field switch
    {
        FilterField.Path => $"{table}.path",
        FilterField.Title => $"{table}.title",
        FilterField.Query => $"{table}.query",
        FilterField.Referrer => $"{table}.referrer_domain",
        FilterField.Hostname => $"{table}.hostname",
        FilterField.Tag => $"{table}.tag",
        FilterField.CampaignSource => $"{table}.utm_source",
        FilterField.CampaignMedium => $"{table}.utm_medium",
        FilterField.CampaignName => $"{table}.utm_campaign",
        FilterField.CampaignContent => $"{table}.utm_content",
        FilterField.CampaignTerm => $"{table}.utm_term",
        FilterField.Browser => $"{table}.browser",
        FilterField.OperatingSystem => $"{table}.operating_system",
        FilterField.Device => $"{table}.device",
        FilterField.Screen => $"{table}.screen",
        FilterField.Language => $"lower(left({table}.language, 2))",
        FilterField.Country => $"{table}.country",
        FilterField.Region => $"{table}.region",
        FilterField.City => $"{table}.city",
        FilterField.DistinctId =>
            $"(select sessions.distinct_id from sessions where sessions.site_id = {table}.site_id and sessions.id = {table}.session_id)",
        FilterField.ReferrerBrand => ReferrerBrandSql.Expression($"{table}.referrer_domain"),
        FilterField.FullPath => $"({table}.path || case when coalesce({table}.query, '') = '' then '' else '?' || {table}.query end)",
        _ => throw new ArgumentOutOfRangeException(nameof(field), field, "The field has no column."),
    };
}
