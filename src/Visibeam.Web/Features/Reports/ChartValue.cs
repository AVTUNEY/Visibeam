using Visibeam.Analytics.Series;
using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Features.Reports;

public sealed record ChartValue(DateTimeOffset At, double? Value, string? Words = null)
{
    public static IReadOnlyList<ChartValue>? Of(IReadOnlyList<SeriesPoint>? points, HeadlineMetric metric) =>
        points?.Select(point => new ChartValue(point.At, metric == HeadlineMetric.Views ? point.Views : point.Visitors)).ToArray();
}
