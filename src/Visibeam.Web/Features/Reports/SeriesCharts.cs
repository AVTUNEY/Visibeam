using Microsoft.Extensions.Localization;
using Visibeam.Components.Charts;
using Visibeam.Components.Formatting;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Reports;

public sealed class SeriesCharts(ReportFormat format, ReportAddress address, IStringLocalizer<Text> text, TimeZoneInfo zone, DateTimeOffset loadedAt, DateRange range)
{
    private const string NoValue = "–";

    public Func<double?, string>? ValueText { get; init; }

    public SeriesChartModel? OverRange(string name, IReadOnlyList<ChartValue>? series, IReadOnlyList<ChartValue>? before, BucketUnit unit)
    {
        if (series is not { Count: > 0 })
        {
            return null;
        }

        var current = series.Count(point => point.At <= loadedAt) - 1;
        return new(
            name,
            text[address.Comparison == ComparisonKind.YearBefore ? "CompareYearBefore" : "ComparePreviousPeriod"],
            [.. series.Select((point, index) => Point(point, before is not null && index < before.Count ? before[index] : null, unit))],
            Ticks([.. series, .. (before ?? []).Take(series.Count)]),
            loadedAt < range.Until ? current : -1);
    }

    public SeriesChartModel? OverDates(string name, IReadOnlyList<ChartValue> series, BucketUnit unit) => series.Count == 0
        ? null
        : new(
            name,
            "",
            [.. series.Select(point => new SeriesChartPoint(format.Bucket(point.At, unit), Moment(point.At, unit), point.Value, Show(point.Value)))],
            Ticks(series),
            -1);

    private string Show(double? value) => ValueText?.Invoke(value) ?? format.Number(value);

    private string Moment(DateTimeOffset at, BucketUnit unit) => unit == BucketUnit.Day
        ? format.Date(DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, zone).DateTime))
        : format.Moment(at, unit);

    private IReadOnlyList<ChartTick> Ticks(IReadOnlyList<ChartValue> points)
    {
        var values = points.Select(static point => point.Value ?? 0).ToArray();
        var ticks = values.All(static value => double.IsInteger(value) && value >= 0)
            ? NiceScale.Ticks((long)values.Max()).Select(static tick => (double)tick)
            : NiceScale.Ticks(values.Min(), values.Max());
        return [.. ticks.Select(tick => new ChartTick(tick, ValueText?.Invoke(tick) ?? format.Compact(tick)))];
    }

    private SeriesChartPoint Point(ChartValue point, ChartValue? before, BucketUnit unit)
    {
        var hasStarted = point.At <= loadedAt;
        return new(
            format.Bucket(point.At, unit),
            format.Moment(point.At, unit),
            hasStarted ? point.Value : null,
            hasStarted ? point.Words ?? Show(point.Value) : NoValue,
            before?.Value,
            before is null ? null : before.Words ?? Show(before.Value),
            before is null ? null : format.Moment(before.At, unit),
            hasStarted ? Zoom(point.At, unit) : null);
    }

    private string? Zoom(DateTimeOffset at, BucketUnit unit)
    {
        if (unit is BucketUnit.Minute or BucketUnit.Hour)
        {
            return null;
        }

        var first = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, zone).DateTime);
        var last = unit switch
        {
            BucketUnit.Month => first.AddMonths(1).AddDays(-1),
            BucketUnit.Year => first.AddYears(1).AddDays(-1),
            _ => first,
        };
        return (address with { Range = RangeSelection.Between(first, last) }).Url;
    }
}
