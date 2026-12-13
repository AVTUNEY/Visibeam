using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Revenue;
using Visibeam.Components.Charts;
using Visibeam.Components.Figures;
using Visibeam.Components.Formatting;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Revenue;

public sealed class RevenuePresenter(RevenueData data, ReportState<RevenueData> state, ReportAddress address, ReportFormat format, IStringLocalizer<Text> text, TimeZoneInfo zone)
{
    private readonly RevenueChoices _choices = new(address);
    private readonly ValueNames _names = new(text);

    public string Money(decimal? amount) => format.Money(amount, data.Currency!);

    internal IEnumerable<RevenueReadout> Figures(RevenueTotals now)
    {
        var before = data.TotalsBefore;
        yield return Readout("Revenue", now.Sum, before?.Sum, Compact, RevenueFigure.Revenue);
        yield return Readout("RevenueOrders", now.Orders, before?.Orders, Count, RevenueFigure.Orders);
        yield return Readout("RevenueAverage", now.Average, before?.Average, Compact);
        yield return Readout("RevenueBuyers", now.Buyers, before?.Buyers, Count);
        yield return Readout("RevenuePerVisitor", now.PerVisitor, before?.PerVisitor, Compact);
    }

    public SeriesChartModel? Chart()
    {
        var name = _choices.Figure == RevenueFigure.Orders ? text["RevenueOrders"].Value : text["RevenueIn", data.Currency!].Value;
        return new SeriesCharts(format, address, text, zone, state.LoadedAt, state.Range)
            .OverRange(_choices.Pace == RevenuePace.Cumulative ? text["RevenueSoFar", name] : name, Values(data.Series), Values(data.SeriesBefore), state.Unit);
    }

    public IReadOnlyList<RankItem>? Events() => data.Events?.Select(row =>
    {
        var isCurrent = row.Name == _choices.Event;
        return Item(row.Name, row.Sum, row.Orders, data.Events.Sum(static item => item.Sum)) with
        {
            Href = _choices.Of(isCurrent ? null : row.Name).Url,
            IsCurrent = isCurrent,
        };
    }).ToArray();

    public IReadOnlyList<RankItem>? Rows(FilterField field) => data.Lists.GetValueOrDefault(field)?.Select(row =>
        Item(row.Value.Length == 0 ? text[field is FilterField.Referrer or FilterField.ReferrerBrand ? "NoReferrer" : "NotSet"] : _names.Of(field, row.Value), row.Sum, row.Orders, data.Totals?.Sum ?? 0) with
        {
            Detail = row.Country is { } country ? ValueNames.Country(country) : null,
            Href = row.Value.Length == 0 ? null : address.Choose(TableChoices.PageKey, null).Narrow(field, row.Value, row.Country).Url,
            Mark = row.Value.Length == 0 ? null : ValueMarks.Of(field, row.Value, row.Country),
        }).ToArray();

    private RankItem Item(string label, decimal sum, long orders, decimal total)
    {
        var share = total == 0 ? 0 : (double)Math.Min(1, sum / total);
        return new(label, Money(sum), format.Percent(share), share) { Second = format.Number(orders) };
    }

    private RevenueReadout Readout(string name, decimal? now, decimal? before, Func<decimal?, string> words, RevenueFigure? shows = null) => new(
        text[name],
        words(now),
        now is { } current && before is { } earlier and not 0 ? (double)((current - earlier) / earlier) : null,
        state.ComparedRange is null ? null : (before is null or 0 ? text["NoComparison"] : text["ChangeFrom", words(before)]).Value,
        shows);

    private string Compact(decimal? amount) => format.CompactMoney(amount, data.Currency!);

    private string Count(decimal? count) => format.Compact((long)(count ?? 0));

    private ChartValue[]? Values(IReadOnlyList<RevenuePoint>? points)
    {
        var total = 0m;
        return points?.Select(point =>
        {
            var value = _choices.Figure == RevenueFigure.Orders ? point.Orders : point.Sum;
            total += value;
            var shown = _choices.Pace == RevenuePace.Cumulative ? total : value;
            return new ChartValue(point.At, (double)shown, _choices.Figure == RevenueFigure.Orders ? format.Number((long)shown) : Money(shown));
        }).ToArray();
    }
}
