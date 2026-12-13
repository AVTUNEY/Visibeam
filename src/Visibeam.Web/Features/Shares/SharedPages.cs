using Visibeam.Domain.Sharing;
using Visibeam.Storage.Shares;
using Visibeam.Web.Features.Attribution;
using Visibeam.Web.Features.Breakdown;
using Visibeam.Web.Features.Campaigns;
using Visibeam.Web.Features.Compare;
using Visibeam.Web.Features.Events;
using Visibeam.Web.Features.Journeys;
using Visibeam.Web.Features.Overview;
using Visibeam.Web.Features.Realtime;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Features.Retention;
using Visibeam.Web.Features.Revenue;
using Visibeam.Web.Features.SavedReports;
using Visibeam.Web.Features.Vitals;

namespace Visibeam.Web.Features.Shares;

public static class SharedPages
{
    private static readonly Dictionary<ShareSection, (SiteSection Section, Type Page)> _pages = new()
    {
        [ShareSection.Overview] = (SiteSection.Overview, typeof(OverviewPage)),
        [ShareSection.Realtime] = (SiteSection.Realtime, typeof(RealtimePage)),
        [ShareSection.Breakdown] = (SiteSection.Breakdown, typeof(BreakdownPage)),
        [ShareSection.Compare] = (SiteSection.Compare, typeof(ComparePage)),
        [ShareSection.Events] = (SiteSection.Events, typeof(EventsPage)),
        [ShareSection.Goals] = (SiteSection.Goals, typeof(GoalsPage)),
        [ShareSection.Funnels] = (SiteSection.Funnels, typeof(FunnelsPage)),
        [ShareSection.Journeys] = (SiteSection.Journeys, typeof(JourneysPage)),
        [ShareSection.Retention] = (SiteSection.Retention, typeof(RetentionPage)),
        [ShareSection.Campaigns] = (SiteSection.Campaigns, typeof(CampaignsPage)),
        [ShareSection.Revenue] = (SiteSection.Revenue, typeof(RevenuePage)),
        [ShareSection.Attribution] = (SiteSection.Attribution, typeof(AttributionPage)),
        [ShareSection.Vitals] = (SiteSection.Vitals, typeof(VitalsPage)),
    };

    public static SiteSection Of(ShareSection section) => _pages[section].Section;

    public static Type? Find(SharedView share, string segment) =>
        share.Sections.Where(section => _pages[section].Section.Segment == segment).Select(static section => _pages[section].Page).FirstOrDefault();

    public static IReadOnlyList<SectionGroup> Groups(SharedView share)
    {
        var shown = share.Sections.Select(Of).ToHashSet();
        return
        [
            .. SectionGroup.All.Select(group => group with { Sections = [.. group.Sections.Where(shown.Contains)] }).Where(static group => group.Sections.Count > 0),
        ];
    }
}
