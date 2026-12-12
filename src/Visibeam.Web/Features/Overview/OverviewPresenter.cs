using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Lists;
using Visibeam.Analytics.Series;
using Visibeam.Components.Charts;
using Visibeam.Components.Figures;
using Visibeam.Components.Formatting;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Annotations;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Overview;

public sealed class OverviewPresenter(OverviewData data, ReportState<OverviewData> state, ReportAddress address, ReportFormat format, ValueNames names, IStringLocalizer<Text> text, TimeZoneInfo zone)
{
    private readonly OverviewChoices _choices = new(address);

    public SeriesChartModel? Chart()
    {
        if (data.Series is not { Count: > 0 } series)
        {
            return null;
        }

        var before = data.SeriesBefore;
        var points = series.Select((point, index) => Point(point, before is not null && index < before.Count ? before[index] : null)).ToArray();
        var highest = Math.Max(series.Max(Value), before is { Count: > 0 } ? before.Take(series.Count).Max(Value) : 0);
        var current = LastStarted(series);
        var isRunning = state.LoadedAt < state.Range.Until && current >= 0;
        return new(
            text[_choices.Metric.ToString()],
            text[address.Comparison == ComparisonKind.YearBefore ? "CompareYearBefore" : "ComparePreviousPeriod"],
            points,
            [.. NiceScale.Ticks(highest).Select(tick => new ChartTick(tick, format.Compact(tick)))],
            isRunning ? current : -1)
        {
            Markers = NoteMarkers.For(data.Notes ?? [], [.. series.Select(static point => point.At)], zone, format),
        };
    }

    public IReadOnlyList<RankItem>? Rows(ListKind kind)
    {
        if (data.Lists.GetValueOrDefault(kind) is not { } rows)
        {
            return null;
        }

        var total = data.Headline?.Visitors ?? 0;
        return
        [
            .. rows.Take(OverviewLoader.RowsPerList).Select(row =>
            {
                var fraction = total == 0 ? 0 : Math.Min(1, (double)row.Visitors / total);
                var field = FieldOf(kind);
                return new RankItem(
                    names.Of(kind, row.Value),
                    format.Number(row.Visitors),
                    format.Percent(fraction),
                    fraction,
                    row.Country is { } country ? ValueNames.Country(country) : null,
                    field is { } known ? Filtered(known, row).Url : null,
                    ValueMarks.Of(kind, row));
            }),
        ];
    }

    public IReadOnlyList<WorldPlace>? Places()
    {
        var total = Math.Max(1, data.Headline?.Visitors ?? 1);
        return data.Lists.GetValueOrDefault(ListKind.Countries)?
            .Select(row => new WorldPlace(row.Value, ValueNames.Country(row.Value), format.Number(row.Visitors), (double)row.Visitors / total))
            .ToArray();
    }

    public static double? Change(double? now, double? before) =>
        now is { } current && before is { } earlier && earlier != 0 ? (current - earlier) / earlier : null;

    private ReportAddress Filtered(FilterField field, ListRow row)
    {
        var filtered = address.With(new ReportFilter(field, FilterOperator.Is, [row.Value]));
        return field == FilterField.City && row.Country is { } country
            ? filtered.With(new ReportFilter(FilterField.Country, FilterOperator.Is, [country]))
            : filtered;
    }

    private SeriesChartPoint Point(SeriesPoint point, SeriesPoint? before)
    {
        var hasStarted = point.At <= state.LoadedAt;
        return new(
            format.Bucket(point.At, state.Unit),
            format.Moment(point.At, state.Unit),
            hasStarted ? Value(point) : null,
            hasStarted ? format.Number(Value(point)) : "–",
            before is null ? null : Value(before),
            before is null ? null : format.Number(Value(before)),
            before is null ? null : format.Moment(before.At, state.Unit),
            hasStarted ? Zoom(point.At) : null);
    }

    private string? Zoom(DateTimeOffset at)
    {
        if (state.Unit is BucketUnit.Minute or BucketUnit.Hour)
        {
            return null;
        }

        var first = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, zone).DateTime);
        var last = state.Unit switch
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
        for (var index = 0; index < series.Count && series[index].At <= state.LoadedAt; index++)
        {
            last = index;
        }

        return last;
    }

    private long Value(SeriesPoint point) => _choices.Metric == HeadlineMetric.Views ? point.Views : point.Visitors;

    private static FilterField? FieldOf(ListKind kind) => kind switch
    {
        ListKind.Pages => FilterField.Path,
        ListKind.EntryPages => FilterField.EntryPage,
        ListKind.ExitPages => FilterField.ExitPage,
        ListKind.Channels => FilterField.Channel,
        ListKind.Titles => FilterField.Title,
        ListKind.Referrers => FilterField.Referrer,
        ListKind.Browsers => FilterField.Browser,
        ListKind.OperatingSystems => FilterField.OperatingSystem,
        ListKind.Devices => FilterField.Device,
        ListKind.Screens => FilterField.Screen,
        ListKind.Languages => FilterField.Language,
        ListKind.Countries => FilterField.Country,
        ListKind.Regions => FilterField.Region,
        ListKind.Cities => FilterField.City,
        _ => null,
    };
}
