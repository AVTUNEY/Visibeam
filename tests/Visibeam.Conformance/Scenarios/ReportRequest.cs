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
    public IReadOnlyList<ListKind> FullLists { get; init; } = [];

    public IReadOnlyList<FilterField> Breakdown { get; init; } = [];

    public bool WantsTrend { get; init; }

    public bool AsSegment { get; init; }

    public CohortFilter? Cohort { get; init; }

    public string? Find { get; init; }

    public bool WantsSessions { get; init; }

    public bool WantsWeekly { get; init; }

    public bool WantsRealtime { get; init; }

    public BehaviourRequest? Behaviour { get; init; }

    public GrowthRequest? Growth { get; init; }

    public bool WantsVitals { get; init; }

    public bool WantsRecording { get; init; }
}
