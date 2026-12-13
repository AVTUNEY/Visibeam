using Visibeam.Analytics.Errors;
using Visibeam.Analytics.Querying;
using Visibeam.Domain.Monitoring;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Features.Errors;

public sealed class ErrorChoices(ReportAddress address)
{
    public const string StandardSort = "last";
    public const int OccurrencesPerPage = 20;

    private const string StatusKey = "status";
    private const string ReleaseKey = "release";
    private const string EnvironmentKey = "environment";
    private const string FigureKey = "show";
    private const string OccurrenceKey = "occurrence";

    private static readonly (string Code, IssueOrder Order)[] _orders =
        [("times", IssueOrder.Occurrences), ("visits", IssueOrder.Visits), ("first", IssueOrder.FirstSeen), (StandardSort, IssueOrder.LastSeen)];

    public static IReadOnlyList<(string Code, IssueOrder Order)> Orders => _orders;

    public static IReadOnlyList<StatusChoice> Statuses { get; } = Enum.GetValues<StatusChoice>();

    public static IReadOnlyList<ErrorFigure> Figures { get; } = Enum.GetValues<ErrorFigure>();

    public TableChoices Table { get; } = new(address);

    public StatusChoice Status => address.Choice(StatusKey, Statuses);

    public string? Release => address.Choice(ReleaseKey);

    public string? Environment => address.Choice(EnvironmentKey);

    public ErrorFigure Figure => address.Choice(FigureKey, Figures);

    public Guid? Occurrence => Guid.TryParse(address.Choice(OccurrenceKey), out var id) ? id : null;

    public string Sort => _orders.Any(item => item.Code == Table.Sort) ? Table.Sort! : StandardSort;

    public IssueOrder Order => _orders.First(item => item.Code == Sort).Order;

    public bool IsAscending => Table.IsAscending(byNature: false);

    public bool IsNarrowed => Status != StatusChoice.All || Release is not null || Environment is not null || Table.Search.Length > 0;

    public ErrorFilter Filter => new()
    {
        Status = Status switch
        {
            StatusChoice.Unresolved => IssueStatus.Unresolved,
            StatusChoice.Resolved => IssueStatus.Resolved,
            StatusChoice.Ignored => IssueStatus.Ignored,
            _ => null,
        },
        Release = Release,
        Environment = Environment,
        Search = Table.Search,
    };

    public PageRequest Page(int size) => new(address.PageChoice(TableChoices.PageKey), size);

    public string Of(StatusChoice status) => FirstPage.Choose(StatusKey, status, Statuses).Url;

    public string Of(ErrorFigure figure) => address.Choose(FigureKey, figure, Figures).Url;

    public string OfRelease(string? release) => FirstPage.Choose(ReleaseKey, release).Url;

    public string OfEnvironment(string? environment) => FirstPage.Choose(EnvironmentKey, environment).Url;

    public string OfOccurrence(Guid id) => address.Choose(OccurrenceKey, id.ToString()).Url;

    private ReportAddress FirstPage => address.Choose(TableChoices.PageKey, null);
}
