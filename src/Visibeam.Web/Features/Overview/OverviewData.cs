using Visibeam.Analytics.Activity;
using Visibeam.Analytics.Headline;
using Visibeam.Analytics.Lists;
using Visibeam.Analytics.Series;
using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Features.Overview;

public sealed record OverviewData
{
    public required string Url { get; init; }

    public required DateTimeOffset LoadedAt { get; init; }

    public required DateRange Range { get; init; }

    public DateRange? ComparedRange { get; init; }

    public required BucketUnit Unit { get; init; }

    public required SiteActivity? Activity { get; init; }

    public HeadlineResult? Headline { get; init; }

    public HeadlineResult? HeadlineBefore { get; init; }

    public IReadOnlyList<SeriesPoint>? Series { get; init; }

    public IReadOnlyList<SeriesPoint>? SeriesBefore { get; init; }

    public Dictionary<ListKind, IReadOnlyList<ListRow>?> Lists { get; init; } = [];

    public bool IsWaiting => Activity is { FirstEventAt: null };
}
