using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Series;
using Visibeam.Components.Charts;
using Visibeam.Components.Formatting;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Reports;

public sealed class SeriesCharts(ReportAddress address, HeadlineMetric metric, DateTimeOffset loadedAt, DateRange range, BucketUnit unit, SiteContext context, IStringLocalizer<Text> text)
{
    private readonly ReportFormat _format = context.Format;

    public SeriesChartModel? Chart(IReadOnlyList<SeriesPoint>? shown, IReadOnlyList<SeriesPoint>? before)
    {
        if (shown is not { Count: > 0 } series)
        {
            return null;
        }

        var points = series.Select((point, index) => Point(point, before is not null && index < before.Count ? before[index] : null)).ToArray();
        var highest = Math.Max(series.Max(Value), before is { Count: > 0 } ? before.Take(series.Count).Max(Value) : 0);
        var current = LastStarted(series);
        var isRunning = loadedAt < range.Until && current >= 0;
        return new(
            text[metric.ToString()],
            text[address.Comparison == ComparisonKind.YearBefore ? "CompareYearBefore" : "ComparePreviousPeriod"],
            points,
            [.. NiceScale.Ticks(highest).Select(tick => new ChartTick(tick, _format.Compact(tick)))],
            isRunning ? current : -1);
    }

    private SeriesChartPoint Point(SeriesPoint point, SeriesPoint? before)
    {
        var hasStarted = point.At <= loadedAt;
        return new(
            _format.Bucket(point.At, unit),
            _format.Moment(point.At, unit),
            hasStarted ? Value(point) : null,
            hasStarted ? _format.Number(Value(point)) : "–",
            before is null ? null : Value(before),
            before is null ? null : _format.Number(Value(before)),
            before is null ? null : _format.Moment(before.At, unit),
            hasStarted ? Zoom(point.At) : null);
    }

    private string? Zoom(DateTimeOffset at)
    {
        if (unit is BucketUnit.Minute or BucketUnit.Hour)
        {
            return null;
        }

        var first = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, context.Zone).DateTime);
        var last = unit switch
        {
            BucketUnit.Month => first.AddMonths(1).AddDays(-1),
            BucketUnit.Year => first.AddYears(1).AddDays(-1),
            _ => first,
        };
        return (address with { Range = RangeSelection.Between(first, last) }).Url;
    }

    private int LastStarted(IReadOnlyList<SeriesPoint> series)
    {
        var last = -1;
        for (var index = 0; index < series.Count && series[index].At <= loadedAt; index++)
        {
            last = index;
        }

        return last;
    }

    private long Value(SeriesPoint point) => metric == HeadlineMetric.Views ? point.Views : point.Visitors;
}
