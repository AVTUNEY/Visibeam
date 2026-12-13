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
        [ListKind.EntryPages, ListKind.ExitPages, ListKind.Titles, ListKind.Queries, ListKind.Hostnames, ListKind.Tags];

    public bool HasPages => site == SiteKind.Website;

    public IReadOnlyList<ListKind> PlaceLists { get; } =
        site == SiteKind.Website ? [ListKind.Countries, ListKind.Regions, ListKind.Cities, ListKind.Languages] : [ListKind.Countries, ListKind.Regions, ListKind.Cities];

    public IReadOnlyList<ListKind> DeviceLists { get; } =
        site == SiteKind.Website ? [ListKind.Browsers, ListKind.OperatingSystems, ListKind.Screens] : [ListKind.Browsers, ListKind.OperatingSystems];

    public string ViewsKey => ViewsKeyOf(site);

    public static string ViewsKeyOf(SiteKind site) => site switch
    {
        SiteKind.Link => "Clicks",
        SiteKind.Pixel => "Openings",
        _ => nameof(HeadlineMetric.Views),
    };

    public string MetricKey => Metric == HeadlineMetric.Views ? ViewsKey : Metric.ToString();

    public HeadlineMetric Metric => address.Choice(HeadlineReadouts.MetricKey, HeadlineReadouts.Metrics);

    public ListKind Referrers => address.Choice(ReferrersKey, ReferrerLists);

    public ListKind Pages => address.Choice(PagesKey, PageLists);

    public ListKind Places => address.Choice(PlacesKey, PlaceLists);

    public ListKind Devices => address.Choice(DevicesKey, DeviceLists);
}
