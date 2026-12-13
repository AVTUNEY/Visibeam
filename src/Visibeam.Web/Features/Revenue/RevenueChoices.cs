using Visibeam.Analytics.Querying;
using Visibeam.Analytics.Revenue;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Revenue;

public sealed class RevenueChoices(ReportAddress address)
{
    public const string CampaignsKey = "campaigns";
    public const string SourcesKey = "sources";
    public const string PlacesKey = "places";
    public const string SoftwareKey = "software";
    public const string StandardSort = "last";

    private const string CurrencyKey = "currency";
    private const string EventKey = "event";
    private const string FigureKey = "show";
    private const string PaceKey = "chart";
    private const int LongestCurrency = 10;

    private static readonly RevenueFigure[] _figures = Enum.GetValues<RevenueFigure>();
    private static readonly RevenuePace[] _paces = Enum.GetValues<RevenuePace>();

    public static IReadOnlyList<(string Code, RevenueOrder Order)> Sorts { get; } =
        [(StandardSort, RevenueOrder.LastOrder), ("amount", RevenueOrder.Sum), ("orders", RevenueOrder.Orders)];

    public static IReadOnlyList<FilterField> CampaignLists { get; } =
        [FilterField.CampaignName, FilterField.CampaignSource, FilterField.CampaignMedium, FilterField.CampaignContent, FilterField.CampaignTerm];

    public static IReadOnlyList<FilterField> SourceLists { get; } =
        [FilterField.Channel, FilterField.Referrer, FilterField.ReferrerBrand, FilterField.EntryPage];

    public static IReadOnlyList<FilterField> PlaceLists { get; } = [FilterField.Country, FilterField.Region, FilterField.City, FilterField.Language];

    public static IReadOnlyList<FilterField> SoftwareLists { get; } = [FilterField.Browser, FilterField.OperatingSystem];

    public static IReadOnlyList<RevenuePace> Paces => _paces;

    public string? Currency => address.Choice(CurrencyKey) is { Length: <= LongestCurrency } code ? code.ToUpperInvariant() : null;

    public string? Event => address.Choice(EventKey);

    public RevenueFigure Figure => address.Choice(FigureKey, _figures);

    public RevenuePace Pace => address.Choice(PaceKey, _paces);

    public TableChoices Table { get; } = new(address);

    public string Sort => Sorts.Any(item => item.Code == Table.Sort) ? Table.Sort! : StandardSort;

    public IReadOnlyList<FilterField> Lists =>
        [List(CampaignsKey, CampaignLists), List(SourcesKey, SourceLists), List(PlacesKey, PlaceLists), FilterField.Device, List(SoftwareKey, SoftwareLists)];

    public FilterField List(string key, IReadOnlyList<FilterField> lists) => address.Choice(key, lists);

    public RevenueBuyersRequest Buyers(RevenueRequest request) => new(request, new PageRequest(address.PageChoice(TableChoices.PageKey), TableChoices.RowsPerPage))
    {
        Order = Sorts.First(item => item.Code == Sort).Order,
        IsAscending = Table.IsAscending(byNature: false),
    };

    public ReportAddress InCurrency(string code) => FirstPage.Choose(EventKey, null).Choose(CurrencyKey, code);

    public ReportAddress Of(string? name) => FirstPage.Choose(EventKey, name);

    public ReportAddress Of(RevenueFigure figure) => address.Choose(FigureKey, figure, _figures);

    public ReportAddress Of(RevenuePace pace) => address.Choose(PaceKey, pace, _paces);

    private ReportAddress FirstPage => address.Choose(TableChoices.PageKey, null);
}
