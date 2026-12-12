using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Lists;
using Visibeam.Components.Charts;
using Visibeam.Components.Figures;
using Visibeam.Components.Formatting;
using Visibeam.Web.Features.Annotations;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Overview;

public sealed class OverviewPresenter(OverviewData data, ReportState<OverviewData> state, ReportAddress address, ReportFormat format, ValueNames names, IStringLocalizer<Text> text, TimeZoneInfo zone)
{
    private readonly OverviewChoices _choices = new(address);

    public SeriesChartModel? Chart() => new SeriesCharts(format, address, text, zone, state.LoadedAt, state.Range).OverRange(
        text[_choices.Metric.ToString()], ChartValue.Of(data.Series, _choices.Metric), ChartValue.Of(data.SeriesBefore, _choices.Metric), state.Unit) is { } chart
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
                return new RankItem(
                    names.Of(kind, row.Value),
                    format.Number(row.Visitors),
                    format.Percent(fraction),
                    fraction,
                    row.Country is { } country ? ValueNames.Country(country) : null,
                    address.Narrow(ListFields.Of(kind), row.Value, row.Country).Url,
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
}
