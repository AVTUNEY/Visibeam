using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Properties;
using Visibeam.Components.Charts;
using Visibeam.Components.Figures;
using Visibeam.Components.Formatting;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Properties;

public sealed class PropertyPresenter(PropertyData data, ReportAddress address, ReportFormat format, IStringLocalizer<Text> text)
{
    private readonly PropertyChoices _choices = new(address);

    public IReadOnlyList<RankItem>? Names()
    {
        var holders = Math.Max(1, data.Totals?.Holders ?? data.Names?.Max(static name => (long?)name.Count) ?? 1);
        return data.Names?.Select(name =>
        {
            var key = new PropertyKey(name.Key, name.Kind);
            return new RankItem(
                name.Key, format.Number(name.Count), format.Percent(Share(name.Count, holders)), Share(name.Count, holders), text[$"Kind{name.Kind}"], _choices.Of(key).Url)
            {
                IsCurrent = key == data.Selected,
            };
        }).ToArray();
    }

    public IReadOnlyList<RankItem>? Values()
    {
        var canChoose = data.Selected?.Kind != PropertyKind.Date;
        return data.Breakdown?.Rows.Select(row =>
        {
            var share = Share(row.Count, Math.Max(1, data.Breakdown.Total));
            var isCurrent = canChoose && row.Value == _choices.Value;
            return new RankItem(
                Name(row.Value),
                format.Number(row.Count),
                format.Percent(share),
                share,
                Href: canChoose && row.Value.Length > 0 ? _choices.Of(isCurrent ? null : row.Value).Url : null)
            {
                IsCurrent = isCurrent,
            };
        }).ToArray();
    }

    public IReadOnlyList<(string Label, string Value, string Href, bool IsCurrent)> Figures(NumberStatistics numbers) =>
    [
        .. PropertyChoices.Statistics.Select(statistic => (
            text[$"Statistic{statistic}"].Value,
            format.Compact(Of(numbers, statistic)),
            _choices.Of(statistic).Url,
            statistic == _choices.Statistic)),
    ];

    public SeriesChartModel? Chart(SeriesCharts charts, BucketUnit unit) => data switch
    {
        { NumberSeries: { } numbers } => charts.OverRange(
            text["StatisticOf", text[$"Statistic{_choices.Statistic}"], data.Selected!.Name],
            [.. numbers.Select(point => new ChartValue(point.At, Of(point.Statistics, _choices.Statistic)))],
            null,
            unit),
        { Series: { } series } => charts.OverRange(
            _choices.Value is { } value ? Name(value) : text["AllValues"],
            [.. series.Select(static point => new ChartValue(point.At, point.Count))],
            null,
            unit),
        { Dates: { } dates } => charts.OverDates(
            data.Selected!.Name, [.. dates.Points.Select(static point => new ChartValue(point.At, point.Count))], dates.Unit),
        _ => null,
    };

    public IReadOnlyList<string> Columns() => [.. (data.Names ?? []).Select(static name => name.Key).Distinct()];

    public string Cell(PropertyTableRow row, string key) => string.Join(", ", row.Properties.Where(property => property.Key == key).Select(Show));

    public string Show(EventProperty property) => property.Kind switch
    {
        PropertyKind.Number => property.Number is { } number ? format.Exact(number) : "",
        PropertyKind.Date => property.Date is { } date ? format.Timestamp(date) : "",
        PropertyKind.Boolean => YesOrNo(property.Text ?? ""),
        PropertyKind.List => Items(property.Text),
        _ => property.Text ?? "",
    };

    private string Name(string value) => data.Selected?.Kind switch
    {
        _ when value.Length == 0 => text["EmptyValue"],
        PropertyKind.Boolean => YesOrNo(value),
        PropertyKind.Date when DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) => format.Date(day),
        _ => value,
    };

    private string YesOrNo(string value) => value switch
    {
        "true" => text["ValueYes"],
        "false" => text["ValueNo"],
        _ => value,
    };

    private static string Items(string? json)
    {
        if (json is null)
        {
            return "";
        }

        try
        {
            using var list = JsonDocument.Parse(json);
            return list.RootElement.ValueKind == JsonValueKind.Array ? string.Join(", ", list.RootElement.EnumerateArray()) : json;
        }
        catch (JsonException)
        {
            return json;
        }
    }

    private static double? Of(NumberStatistics numbers, NumberStatistic statistic) => statistic switch
    {
        NumberStatistic.Sum => numbers.Sum ?? 0,
        NumberStatistic.Average => numbers.Average,
        NumberStatistic.Median => numbers.Median,
        NumberStatistic.Percentile95 => numbers.Percentile95,
        NumberStatistic.Minimum => numbers.Minimum,
        NumberStatistic.Maximum => numbers.Maximum,
        _ => numbers.Count,
    };

    private static double Share(long count, long total) => Math.Min(1, (double)count / total);
}
