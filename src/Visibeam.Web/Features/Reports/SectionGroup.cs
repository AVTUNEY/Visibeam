namespace Visibeam.Web.Features.Reports;

public sealed record SectionGroup(string TextKey, IReadOnlyList<SiteSection> Sections)
{
    public static IReadOnlyList<SectionGroup> All { get; } =
    [
        new("GroupTraffic", [SiteSection.Overview, SiteSection.Realtime, SiteSection.Breakdown, SiteSection.Compare]),
        new("GroupBehaviour", [SiteSection.Events, SiteSection.Sessions]),
        new("GroupMonitoring", [SiteSection.Vitals, SiteSection.Errors]),
    ];

    public static SectionGroup? Of(SiteSection section) => All.FirstOrDefault(group => group.Sections.Contains(section));
}
