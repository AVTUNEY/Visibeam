using Visibeam.Analytics.Headline;
using Visibeam.Analytics.Lists;
using Visibeam.Analytics.Series;
using Visibeam.Storage.Configuration;

namespace Visibeam.Web.Features.Overview;

public sealed record OverviewData
{
    public HeadlineResult? Headline { get; init; }

    public HeadlineResult? HeadlineBefore { get; init; }

    public IReadOnlyList<SeriesPoint>? Series { get; init; }

    public IReadOnlyList<SeriesPoint>? SeriesBefore { get; init; }

    public IReadOnlyList<Annotation>? Notes { get; init; }

    public IReadOnlyList<Alert>? Alerts { get; init; }

    public Dictionary<ListKind, IReadOnlyList<ListRow>?> Lists { get; init; } = [];
}
