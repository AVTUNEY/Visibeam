using Visibeam.Analytics.Querying;

namespace Visibeam.Analytics.Attribution;

internal static class AttributionSql
{
    private static readonly (AdPlatform Platform, string Column)[] _clickIds =
    [
        (AdPlatform.Google, "google_click_id"),
        (AdPlatform.Meta, "meta_click_id"),
        (AdPlatform.Microsoft, "microsoft_click_id"),
        (AdPlatform.TikTok, "tiktok_click_id"),
        (AdPlatform.LinkedIn, "linkedin_click_id"),
        (AdPlatform.X, "x_click_id"),
    ];

    private static readonly (AttributionSource Source, string Value)[] _columns =
    [
        (AttributionSource.Referrer, "clicks.referrer_domain"),
        (AttributionSource.AdPlatform, $"case {string.Join(' ', _clickIds.Select(static id => $"when clicks.{id.Column} <> '' then '{id.Platform}'"))} end"),
        (AttributionSource.CampaignSource, "clicks.utm_source"),
        (AttributionSource.CampaignMedium, "clicks.utm_medium"),
        (AttributionSource.CampaignName, "clicks.utm_campaign"),
        (AttributionSource.CampaignContent, "clicks.utm_content"),
        (AttributionSource.CampaignTerm, "clicks.utm_term"),
    ];

    public static string Sources { get; } = string.Join(", ", _columns.Select(static column => $"({(short)column.Source}::smallint, {column.Value})"));

    public static string NamesASource { get; } =
        "(" + string.Join(
            " or ",
            _clickIds.Select(static id => id.Column)
                .Concat(["referrer_domain", "utm_source", "utm_medium", "utm_campaign", "utm_content", "utm_term"])
                .Select(static column => $"events.{column} <> ''")) + ")";

    public static string Converts(Conversion conversion, ReportSql sql) => conversion.Kind == ConversionKind.Event
        ? $"events.kind = {ReportSql.CustomEvent} and events.name = {sql.Add(conversion.Value)}"
        : $"events.kind <> {ReportSql.CustomEvent} and events.path = {sql.Add(conversion.Value)}";
}
