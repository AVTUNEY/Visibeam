using Visibeam.Analytics.Changes;
using Visibeam.Analytics.Headline;
using Visibeam.Analytics.Series;
using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Features.Compare;

public sealed record CompareData(FilterField Field, HeadlineMetric Metric)
{
    public HeadlineResult? Now { get; init; }

    public HeadlineResult? Before { get; init; }

    public IReadOnlyList<SeriesPoint>? Series { get; init; }

    public IReadOnlyList<SeriesPoint>? SeriesBefore { get; init; }

    public ChangeResult? Changes { get; init; }
}
