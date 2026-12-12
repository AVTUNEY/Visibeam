using Visibeam.Analytics.Lists;
using Visibeam.Domain.Reporting;

namespace Visibeam.Conformance.Scenarios;

public sealed record ReportRequest(
    string Name,
    DateRange Range,
    string Zone,
    BucketUnit Unit,
    ComparisonKind Compare,
    IReadOnlyList<ReportFilter> Filters,
    bool WantsHeadline,
    bool WantsSeries,
    bool WantsActivity,
    IReadOnlyList<ListKind> Lists,
    EventRequest? Events)
{
    public string? Find { get; init; }

    public bool WantsSessions { get; init; }

    public bool WantsWeekly { get; init; }

    public bool WantsRealtime { get; init; }
}
