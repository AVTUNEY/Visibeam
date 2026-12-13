using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Series;
using Visibeam.Components.Charts;
using Visibeam.Components.Formatting;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Realtime;

public static class RealtimeChart
{
    public static SeriesChartModel? Of(IReadOnlyList<SeriesPoint>? series, HeadlineMetric metric, IStringLocalizer<Text> text, ReportFormat format) =>
        series is not { Count: > 0 }
            ? null
            : new(
                text[metric.ToString()],
                "",
                [.. series.Select(point => new SeriesChartPoint(format.Time(point.At), format.Time(point.At), Value(point, metric), format.Number(Value(point, metric))))],
                [.. NiceScale.Ticks(series.Max(point => Value(point, metric))).Select(tick => new ChartTick(tick, format.Compact(tick)))],
                series.Count - 1);

    private static long Value(SeriesPoint point, HeadlineMetric metric) => metric == HeadlineMetric.Views ? point.Views : point.Visitors;
}
