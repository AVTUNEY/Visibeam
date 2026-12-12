using System.Globalization;
using Visibeam.Components.Figures;

namespace Visibeam.Web.Features.Reports;

public sealed class TableChoices(ReportAddress address)
{
    public const int RowsPerPage = 50;

    private const string SearchKey = "q";
    private const string SortKey = "sort";
    private const string OrderKey = "order";
    private const string PageKey = "page";
    private const string Ascending = "asc";
    private const string Descending = "desc";
    private const int LastPage = 100_000;

    public string Search => address.Choice(SearchKey) ?? "";

    public string? Sort => address.Choice(SortKey);

    public int Page => int.TryParse(address.Choice(PageKey), NumberStyles.None, CultureInfo.InvariantCulture, out var page) ? Math.Clamp(page, 1, LastPage) : 1;

    public int Offset => (Page - 1) * RowsPerPage;

    public bool IsAscending(bool byNature) => address.Choice(OrderKey) switch
    {
        Ascending => true,
        Descending => false,
        _ => byNature,
    };

    public ReportAddress SearchFor(string text) => address.Choose(PageKey, null).Choose(SearchKey, text);

    public ReportAddress OnPage(int page) => address.Choose(PageKey, page <= 1 ? null : page.ToString(CultureInfo.InvariantCulture));

    public TableColumn Column(string text, bool isNumber, string code, string current, string standard)
    {
        var byNature = !isNumber;
        var isCurrent = code == current;
        var isAscending = isCurrent ? IsAscending(byNature) : byNature;
        var next = isCurrent ? !isAscending : byNature;
        var sorted = address.Choose(PageKey, null)
            .Choose(SortKey, code == standard ? null : code)
            .Choose(OrderKey, next == byNature ? null : next ? Ascending : Descending);
        return new(text, isNumber, sorted.Url, !isCurrent ? TableSort.None : isAscending ? TableSort.Ascending : TableSort.Descending);
    }
}
