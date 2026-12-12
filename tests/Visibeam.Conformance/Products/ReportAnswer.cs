using Visibeam.Analytics.Activity;
using Visibeam.Analytics.Headline;
using Visibeam.Analytics.Lists;
using Visibeam.Analytics.Sites;
using Visibeam.Conformance.Comparing;

namespace Visibeam.Conformance.Products;

public sealed record ReportAnswer
{
    public HeadlineResult? Headline { get; init; }

    public HeadlineResult? Comparison { get; init; }

    public IReadOnlyList<SeriesBucket> Series { get; init; } = [];

    public IReadOnlyDictionary<ListKind, IReadOnlyList<ListRow>> Lists { get; init; } = new Dictionary<ListKind, IReadOnlyList<ListRow>>();

    public SiteTrend? Trend { get; init; }

    public SiteActivity? Activity { get; init; }

    public EventFacts? Events { get; init; }
}
