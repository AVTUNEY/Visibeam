using Visibeam.Analytics.Errors;
using Visibeam.Analytics.Recording;

namespace Visibeam.Web.Features.Errors;

public sealed record IssueData
{
    public bool IsMissing { get; init; }

    public Issue? Issue { get; init; }

    public ErrorTotals? Totals { get; init; }

    public ErrorTotals? TotalsBefore { get; init; }

    public IReadOnlyList<ErrorPoint>? Series { get; init; }

    public IReadOnlyList<ErrorPoint>? SeriesBefore { get; init; }

    public OccurrenceList? Occurrences { get; init; }

    public OccurrenceLookup? Occurrence { get; init; }

    public RecordingRow? Recording { get; init; }
}
