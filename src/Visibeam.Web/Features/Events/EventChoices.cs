using Visibeam.Analytics.Events;
using Visibeam.Web.Features.Properties;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Events;

public sealed class EventChoices(ReportAddress address)
{
    public const string EventKey = "event";
    public const string FigureKey = "show";
    public const string SearchKey = "search";
    public const string KindKey = "kind";
    public const string PageKey = "page";

    public static IReadOnlyList<EventFigure> Figures { get; } = [EventFigure.Events, EventFigure.Visitors];

    public static IReadOnlyList<EventLogKind> Kinds { get; } = Enum.GetValues<EventLogKind>();

    public string? Event => address.Choice(EventKey);

    public EventFigure Figure => address.Choice(FigureKey, Figures);

    public string? Search => Event is null ? address.Choice(SearchKey) : null;

    public EventLogKind Kind => address.Choice(KindKey, Kinds);

    public int Page => address.PageChoice(PageKey);

    public ReportAddress Of(string? name) => PropertyChoices.Without(address).Choose(PageKey, null).Choose(KindKey, null).Choose(SearchKey, null).Choose(EventKey, name);

    public ReportAddress Of(EventFigure figure) => address.Choose(FigureKey, figure, Figures);

    public ReportAddress Of(EventLogKind kind) => address.Choose(PageKey, null).Choose(KindKey, kind, Kinds);

    public ReportAddress Searching(string? search) => address.Choose(PageKey, null).Choose(SearchKey, search?.Trim());
}
