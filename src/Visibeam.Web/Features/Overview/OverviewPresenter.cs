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

    public SeriesChartModel? Chart() => new SeriesCharts(format, address, text, zone, state.LoadedAt, state.Range).OverRange(
        text[_choices.Metric.ToString()], Values(data.Series), Values(data.SeriesBefore), state.Unit) is { } chart
        ? chart with { Markers = NoteMarkers.For(data.Notes ?? [], [.. data.Series!.Select(static point => point.At)], zone, format) }
        : null;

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

    private ChartValue[]? Values(IReadOnlyList<SeriesPoint>? points) =>
        points?.Select(point => new ChartValue(point.At, _choices.Metric == HeadlineMetric.Views ? point.Views : point.Visitors)).ToArray();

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
