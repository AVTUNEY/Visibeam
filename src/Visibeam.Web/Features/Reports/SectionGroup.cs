namespace Visibeam.Web.Features.Reports;

public sealed record SectionGroup(string TextKey, IReadOnlyList<SiteSection> Sections)
{
    public static IReadOnlyList<SectionGroup> All { get; } =
    [
        new("GroupTraffic", [SiteSection.Overview, SiteSection.Realtime, SiteSection.Breakdown, SiteSection.Compare]),
        new("GroupBehaviour", [SiteSection.Events, SiteSection.Sessions, SiteSection.Goals, SiteSection.Funnels, SiteSection.Journeys, SiteSection.Retention, SiteSection.Replays, SiteSection.Heatmaps]),
        new("GroupGrowth", [SiteSection.Campaigns, SiteSection.Revenue, SiteSection.Attribution]),
        new("GroupMonitoring", [SiteSection.Vitals, SiteSection.Errors]),
        new("GroupSignals", [SiteSection.Alerts, SiteSection.Schedules]),
    ];

    public static SectionGroup? Of(SiteSection section) => All.FirstOrDefault(group => group.Sections.Contains(section));
}
