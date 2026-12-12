using Visibeam.Analytics.Lists;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Overview;

public sealed class OverviewChoices(ReportAddress address)
{
    public const string MetricKey = "show";
    public const string PagesKey = "pages";
    public const string PlacesKey = "places";
    public const string DevicesKey = "devices";

    public static IReadOnlyList<HeadlineMetric> Metrics { get; } = [HeadlineMetric.Visitors, HeadlineMetric.Views];

    public static IReadOnlyList<ListKind> PageLists { get; } = [ListKind.EntryPages, ListKind.ExitPages, ListKind.Titles];

    public static IReadOnlyList<ListKind> PlaceLists { get; } = [ListKind.Countries, ListKind.Regions, ListKind.Cities, ListKind.Languages];

    public static IReadOnlyList<ListKind> DeviceLists { get; } = [ListKind.Browsers, ListKind.OperatingSystems, ListKind.Screens];

    public HeadlineMetric Metric => address.Choice(MetricKey, Metrics);

    public ListKind Pages => address.Choice(PagesKey, PageLists);

    public ListKind Places => address.Choice(PlacesKey, PlaceLists);

    public ListKind Devices => address.Choice(DevicesKey, DeviceLists);
}
