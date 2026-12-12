using Microsoft.AspNetCore.WebUtilities;
using Visibeam.Analytics.Lists;
using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Features.Overview;

public sealed record OverviewAddress
{
    private const string RangeKey = "range";
    private const string CompareKey = "compare";
    private const string ShowKey = "show";
    private const string FilterKey = "f";
    private const int MostFilters = 20;

    private static readonly (string Code, ComparisonKind Kind)[] _comparisons =
        [("previous", ComparisonKind.PreviousPeriod), ("year", ComparisonKind.YearBefore), ("none", ComparisonKind.None)];

    public required string Path { get; init; }

    public RangeSelection Range { get; init; } = RangeSelection.Default;

    public ComparisonKind Comparison { get; init; } = ComparisonKind.PreviousPeriod;

    public HeadlineMetric Metric { get; init; } = HeadlineMetric.Visitors;

    public IReadOnlyList<ReportFilter> Filters { get; init; } = [];

    public ListKind PageList { get; init; } = ListKind.Pages;

    public ListKind PlaceList { get; init; } = ListKind.Countries;

    public ListKind DeviceList { get; init; } = ListKind.Browsers;

    public static IReadOnlyList<ListKind> PageLists { get; } = [ListKind.Pages, ListKind.EntryPages, ListKind.ExitPages, ListKind.Titles];

    public static IReadOnlyList<ListKind> PlaceLists { get; } = [ListKind.Countries, ListKind.Regions, ListKind.Cities, ListKind.Languages];

    public static IReadOnlyList<ListKind> DeviceLists { get; } = [ListKind.Browsers, ListKind.OperatingSystems, ListKind.Screens];

    public static OverviewAddress Parse(Uri uri)
    {
        var query = QueryHelpers.ParseQuery(uri.Query);
        return new()
        {
            Path = uri.AbsolutePath,
            Range = RangeSelection.Parse(query.GetValueOrDefault(RangeKey)) ?? RangeSelection.Default,
            Comparison = _comparisons.FirstOrDefault(item => item.Code == query.GetValueOrDefault(CompareKey), _comparisons[0]).Kind,
            Metric = query.GetValueOrDefault(ShowKey) == "views" ? HeadlineMetric.Views : HeadlineMetric.Visitors,
            Filters = [.. query.GetValueOrDefault(FilterKey).Select(FilterCode.Parse).OfType<ReportFilter>().Take(MostFilters)],
            PageList = List(query.GetValueOrDefault("pages"), PageLists),
            PlaceList = List(query.GetValueOrDefault("places"), PlaceLists),
            DeviceList = List(query.GetValueOrDefault("devices"), DeviceLists),
        };
    }

    public string With(ReportFilter filter) =>
        Filters.Any(existing => FilterCode.Format(existing) == FilterCode.Format(filter)) ? Url : (this with { Filters = [.. Filters, filter] }).Url;

    public string Without(ReportFilter filter) => (this with { Filters = [.. Filters.Where(existing => !ReferenceEquals(existing, filter))] }).Url;

    public string Url
    {
        get
        {
            List<KeyValuePair<string, string?>> query = [];
            Add(query, RangeKey, Range.Code, RangeSelection.Default.Code);
            Add(query, CompareKey, _comparisons.First(item => item.Kind == Comparison).Code, _comparisons[0].Code);
            Add(query, ShowKey, Code(Metric.ToString()), Code(nameof(HeadlineMetric.Visitors)));
            Add(query, "pages", Code(PageList.ToString()), Code(PageLists[0].ToString()));
            Add(query, "places", Code(PlaceList.ToString()), Code(PlaceLists[0].ToString()));
            Add(query, "devices", Code(DeviceList.ToString()), Code(DeviceLists[0].ToString()));
            query.AddRange(Filters.Select(static filter => KeyValuePair.Create(FilterKey, (string?)FilterCode.Format(filter))));
            return QueryHelpers.AddQueryString(Path, query);
        }
    }

    private static void Add(List<KeyValuePair<string, string?>> query, string key, string value, string standard)
    {
        if (value != standard)
        {
            query.Add(new(key, value));
        }
    }

    private static ListKind List(string? code, IReadOnlyList<ListKind> allowed) => allowed.FirstOrDefault(kind => Code(kind.ToString()) == code, allowed[0]);

    private static string Code(string name) => name.ToLowerInvariant();
}
