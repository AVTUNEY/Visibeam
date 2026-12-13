using Visibeam.Domain.Recording;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Heatmaps;

public sealed class HeatmapChoices(ReportAddress address)
{
    public const int RowsPerPage = 15;

    private const string KindKey = "show";
    private const string PathKey = "path";
    private const string WidthKey = "width";
    private const string FindKey = "q";

    private static readonly InteractionKind[] _kinds = [InteractionKind.Click, InteractionKind.Scroll];

    public InteractionKind Kind => address.Choice(KindKey, _kinds);

    public string? Path => address.Choice(PathKey);

    public string Find => address.Choice(FindKey)?.Trim() ?? "";

    public int Page => address.PageChoice(TableChoices.PageKey);

    public WidthClass? Width => Enum.TryParse<WidthClass>(address.Choice(WidthKey), ignoreCase: true, out var width) && Enum.IsDefined(width) ? width : null;

    public string Of(InteractionKind kind) => address.Choose(KindKey, kind, _kinds).Choose(TableChoices.PageKey, null).Url;

    public string Of(string path) => address.Choose(PathKey, path).Choose(WidthKey, null).Url;

    public string Of(string path, WidthClass width) => address.Choose(PathKey, path).Choose(WidthKey, width.ToString().ToLowerInvariant()).Url;

    public string OfSearch(string? text) => address.Choose(TableChoices.PageKey, null).Choose(PathKey, null).Choose(WidthKey, null).Choose(FindKey, text?.Trim()).Url;
}
