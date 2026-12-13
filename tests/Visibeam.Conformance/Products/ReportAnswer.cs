using Visibeam.Analytics.Activity;
using Visibeam.Analytics.Breakdown;
using Visibeam.Analytics.Headline;
using Visibeam.Analytics.Lists;
using Visibeam.Analytics.Sites;
using Visibeam.Analytics.Weekly;
using Visibeam.Conformance.Comparing;

namespace Visibeam.Conformance.Products;

public sealed record ReportAnswer
{
    public HeadlineResult? Headline { get; init; }

    public HeadlineResult? Comparison { get; init; }

    public IReadOnlyList<SeriesBucket> Series { get; init; } = [];

    public IReadOnlyDictionary<ListKind, IReadOnlyList<ListRow>> Lists { get; init; } = new Dictionary<ListKind, IReadOnlyList<ListRow>>();

    public IReadOnlyDictionary<ListKind, IReadOnlyList<BreakdownRow>> FullLists { get; init; } = new Dictionary<ListKind, IReadOnlyList<BreakdownRow>>();

    public IReadOnlyList<BreakdownRow> Breakdown { get; init; } = [];

    public SiteTrend? Trend { get; init; }

    public SiteActivity? Activity { get; init; }

    public SessionAnswer? Sessions { get; init; }

    public IReadOnlyList<WeeklyHour> Weekly { get; init; } = [];

    public RealtimeAnswer? Realtime { get; init; }

    public EventFacts? Events { get; init; }

    public BehaviourFacts? Behaviour { get; init; }

    public EventFacts? Growth { get; init; }

    public EventFacts? Vitals { get; init; }

    public EventFacts? Recording { get; init; }
}
