using Visibeam.Analytics.Errors;

namespace Visibeam.Web.Features.Errors;

public sealed record ErrorsData
{
    public ErrorTotals? Totals { get; init; }

    public ErrorTotals? TotalsBefore { get; init; }

    public IReadOnlyList<ErrorPoint>? Series { get; init; }

    public IReadOnlyList<ErrorPoint>? SeriesBefore { get; init; }

    public IssueList? Issues { get; init; }

    public IReadOnlyList<ErrorValue>? Releases { get; init; }

    public IReadOnlyList<ErrorValue>? Environments { get; init; }
}
