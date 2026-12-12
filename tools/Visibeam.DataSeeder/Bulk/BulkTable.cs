namespace Visibeam.DataSeeder.Bulk;

internal sealed record BulkTable(string Name, string Columns, bool IsMonthly = false)
{
    public static BulkTable Sessions { get; } = new(
        "sessions",
        """
        id, workspace_id, site_id, browser, operating_system, device, screen, language, country, region, city,
        first_seen_at, last_seen_at
        """);

    public static BulkTable Visits { get; } = new(
        "visits", "id, workspace_id, site_id, session_id, started_at, ended_at, views, custom_events");

    public static BulkTable Events { get; } = new(
        "events",
        """
        id, workspace_id, site_id, session_id, visit_id, occurred_at, kind, channel, name, path, query, title, hostname,
        referrer_domain, referrer_path, utm_source, utm_medium, utm_campaign, google_click_id,
        browser, operating_system, device, screen, language, country, region, city
        """,
        IsMonthly: true);

    public static BulkTable Properties { get; } = new(
        "event_properties",
        "event_id, workspace_id, site_id, session_id, occurred_at, event_name, key, kind, text_value, number_value, position",
        IsMonthly: true);

    public static BulkTable Revenue { get; } = new(
        "revenue", "event_id, workspace_id, site_id, session_id, occurred_at, event_name, currency, amount", IsMonthly: true);

    public static IReadOnlyList<BulkTable> All { get; } = [Sessions, Visits, Events, Properties, Revenue];

    public string CopyInto(DateOnly month) => $"copy {(IsMonthly ? $"{Name}_{month:yyyy_MM}" : Name)} ({Columns}) from stdin (format binary)";
}
