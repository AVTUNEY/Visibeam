using Visibeam.Analytics.Lists;
using Visibeam.Domain.Reporting;
using Visibeam.Domain.Sites;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Overview;

public sealed class OverviewChoices(ReportAddress address, SiteKind site)
{
    public const string ReferrersKey = "referrers";
    public const string PagesKey = "pages";
    public const string PlacesKey = "places";
    public const string DevicesKey = "devices";

    public static IReadOnlyList<ListKind> ReferrerLists { get; } = [ListKind.Referrers, ListKind.ReferrerBrands];

    public static IReadOnlyList<ListKind> PageLists { get; } =
        [ListKind.EntryPages, ListKind.ExitPages, ListKind.FullPages, ListKind.Titles, ListKind.Queries, ListKind.Hostnames, ListKind.Tags];

    public bool HasPages => site == SiteKind.Website;

    public IReadOnlyList<ListKind> PlaceLists { get; } =
        site == SiteKind.Website ? [ListKind.Countries, ListKind.Regions, ListKind.Cities, ListKind.Languages] : [ListKind.Countries, ListKind.Regions, ListKind.Cities];

    public IReadOnlyList<ListKind> DeviceLists { get; } =
        site == SiteKind.Website ? [ListKind.Browsers, ListKind.OperatingSystems, ListKind.Screens] : [ListKind.Browsers, ListKind.OperatingSystems];

    public string ViewsKey => MetricNames.Views(site);

    public string MetricKey => MetricNames.Of(Metric, site);

    public HeadlineMetric Metric => address.Choice(HeadlineReadouts.MetricKey, HeadlineReadouts.Metrics);

    public ListKind Referrers => address.Choice(ReferrersKey, ReferrerLists);

    public ListKind Pages => address.Choice(PagesKey, PageLists);

    public ListKind Places => address.Choice(PlacesKey, PlaceLists);

    public ListKind Devices => address.Choice(DevicesKey, DeviceLists);
}
