using Visibeam.Analytics.Lists;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Overview;

public sealed class OverviewChoices(ReportAddress address)
{
    public const string ReferrersKey = "referrers";
    public const string PagesKey = "pages";
    public const string PlacesKey = "places";
    public const string DevicesKey = "devices";

    public static IReadOnlyList<ListKind> ReferrerLists { get; } = [ListKind.Referrers, ListKind.ReferrerBrands];

    public static IReadOnlyList<ListKind> PageLists { get; } =
        [ListKind.EntryPages, ListKind.ExitPages, ListKind.Titles, ListKind.Queries, ListKind.Hostnames, ListKind.Tags];

    public static IReadOnlyList<ListKind> PlaceLists { get; } = [ListKind.Countries, ListKind.Regions, ListKind.Cities, ListKind.Languages];

    public static IReadOnlyList<ListKind> DeviceLists { get; } = [ListKind.Browsers, ListKind.OperatingSystems, ListKind.Screens];

    public HeadlineMetric Metric => address.Choice(HeadlineReadouts.MetricKey, HeadlineReadouts.Metrics);

    public ListKind Referrers => address.Choice(ReferrersKey, ReferrerLists);

    public ListKind Pages => address.Choice(PagesKey, PageLists);

    public ListKind Places => address.Choice(PlacesKey, PlaceLists);

    public ListKind Devices => address.Choice(DevicesKey, DeviceLists);
}
