namespace Visibeam.Web.Features.Reports;

public sealed record SiteSection(string TextKey, string Segment)
{
    public static SiteSection Overview { get; } = new("Overview", "");

    public static SiteSection Audiences { get; } = new("Audiences", "audiences");

    public static SiteSection Settings { get; } = new("Settings", "settings");

    public static SiteSection Realtime { get; } = new("Realtime", "realtime");

    public static SiteSection Events { get; } = new("Events", "events");

    public static SiteSection Sessions { get; } = new("Sessions", "sessions");

    public static SiteSection Breakdown { get; } = new("Breakdown", "breakdown");

    public static SiteSection Compare { get; } = new("Compare", "compare");

    public static SiteSection Goals { get; } = new("Goals", "goals");

    public static SiteSection Funnels { get; } = new("Funnels", "funnels");

    public static SiteSection Journeys { get; } = new("Journeys", "journeys");

    public static SiteSection Retention { get; } = new("Retention", "retention");

    public static SiteSection Replays { get; } = new("Replays", "replays");

    public static SiteSection Heatmaps { get; } = new("Heatmaps", "heatmaps");

    public static SiteSection Campaigns { get; } = new("Campaigns", "campaigns");

    public static SiteSection Revenue { get; } = new("Revenue", "revenue");

    public static SiteSection Attribution { get; } = new("Attribution", "attribution");

    public static SiteSection Vitals { get; } = new("Vitals", "vitals");

    public static SiteSection Errors { get; } = new("Errors", "errors");

    public static SiteSection Alerts { get; } = new("Alerts", "alerts");

    public static SiteSection Schedules { get; } = new("Schedules", "reports");

    public static IReadOnlyList<SiteSection> All { get; } = [.. SectionGroup.All.SelectMany(static group => group.Sections)];

    public string Path(SiteContext context) =>
        Segment.Length == 0 ? Paths.Overview(context.Access.Slug, context.Site.Id) : $"{Paths.Overview(context.Access.Slug, context.Site.Id)}/{Segment}";
}
