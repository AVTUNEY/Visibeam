using Microsoft.Extensions.Localization;
using Visibeam.Components.Charts;
using Visibeam.Components.Figures;
using Visibeam.Components.Formatting;
using Visibeam.Domain.Boards;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Overview;
using Visibeam.Web.Features.Properties;
using Visibeam.Web.Features.Realtime;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Features.Revenue;
using Visibeam.Web.Features.SavedReports;
using Visibeam.Web.Features.Vitals;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Boards;

internal sealed class PartPresenter(BoardPart part, PartData data, ReportAddress board, IStringLocalizer<Text> text)
{
    private readonly ReportRequest _request = data.Request!;

    private ReportFormat Format => _request.Context.Format;

    private SeriesCharts Charts => new(Format, board, text, _request.Context.Zone, _request.Now, _request.Scope.Range);

    private OverviewPresenter? Overview => data.Overview is { } overview
        ? new(overview, data.State(overview), _request.Address, new(_request.Address, _request.Context.Site.Kind), Format, new(text), text, _request.Context.Zone)
        : null;

    private PropertyPresenter? Property => data.Property is { } property ? new(property, PropertyAddress, Format, text) : null;

    private ReportAddress PropertyAddress =>
        new PropertyChoices(Section(SiteSection.Events).Choose(Events.EventChoices.EventKey, part.Event)).Of(data.Property!.Selected!);

    public DateRange ChartRange => data.Property?.Dates is { Earliest: { } earliest, Latest: { } latest }
        ? new(earliest, latest.AddTicks(1))
        : data.Now is null ? _request.Scope.Range : Analytics.Realtime.RealtimeWindow.Recent(_request.Now);

    public string ListName => part.Kind == BoardPartKind.Property ? part.Property! : part.Field is { } by ? new PartNames(text).FieldName(part.Kind, by) : "";

    public string ValueHeader => text[part.Kind switch
    {
        BoardPartKind.Property => "Occurrences",
        BoardPartKind.Revenue => "Revenue",
        _ => "Visitors",
    }];

    public IReadOnlyList<WorldPlace> Places() => part.Kind == BoardPartKind.Map ? Overview!.Places() ?? [] : [];

    public IReadOnlyList<RankItem>? List() => part.Kind switch
    {
        BoardPartKind.List => Overview!.Rows(BoardPartLoader.KindOf(part.Field!.Value), BoardPartLoader.RowsOf(part.Height)),
        BoardPartKind.Campaigns => Campaigns(part.Field!.Value),
        BoardPartKind.Property when data.Property!.Breakdown is not null => [.. Property!.Values()!.Take(BoardPartLoader.RowsOf(part.Height))],
        BoardPartKind.Revenue when part.Field is { } field => RevenueAt(Section(SiteSection.Revenue))?.Rows(field),
        _ => null,
    };

    public IReadOnlyList<StepBar>? Steps() => data is { Conversion: { Steps: [{ Visitors: > 0 }, ..] } conversion, Report: { } report }
        ? new ConversionPresenter(conversion, report.Definition, ChoicesOf(report), _request.Address, Format, text).Steps()
        : null;

    public string? Note() => data switch
    {
        { Revenue: { Currency: null } } => text["RevenueEmpty"],
        { Property.Numbers.Count: 0 } => text["NothingInPeriod"],
        { Vitals.Summary: { } summary } when summary.First(item => item.Vital == part.Vital).Spread.Measured == 0 => text["NoVitals"],
        { Report: { } report } => new StepWords(text).Describe(report.Kind, report.Definition),
        _ => null,
    };

    public SeriesChartModel? Chart() => part.Kind switch
    {
        BoardPartKind.Chart when data.Events is { } events => Charts.OverRange(
            text["Events"],
            events.Series?.Select(static point => new ChartValue(point.At, point.Events)).ToArray(),
            events.SeriesBefore?.Select(static point => new ChartValue(point.At, point.Events)).ToArray(),
            _request.Unit),
        BoardPartKind.Chart => Charts.OverRange(
            text[FigureKey], ChartValue.Of(data.Overview!.Series, Metric), ChartValue.Of(data.Overview.SeriesBefore, Metric), _request.Unit),
        BoardPartKind.Now => RealtimeChart.Of(data.Now!.Series, HeadlineMetric.Visitors, text, Format),
        BoardPartKind.Revenue => RevenueAt(board)?.Chart(),
        BoardPartKind.Property when data.Property!.NumberSeries is not null && data.Property.Numbers is { Count: > 0 } => Property!.Chart(Charts, _request.Unit),
        BoardPartKind.Vital => VitalChart(),
        _ => null,
    };

    public IEnumerable<PartReadout> Readouts() => data switch
    {
        { Overview: { Headline: { } now } overview } when part.Kind == BoardPartKind.Chart =>
            [Total(FigureKey, Metric == HeadlineMetric.Views ? now.Views : now.Visitors, Metric == HeadlineMetric.Views ? overview.HeadlineBefore?.Views : overview.HeadlineBefore?.Visitors)],
        { Events: { Totals: { } now } events } => [Total("Events", now.Events, events.TotalsBefore?.Events)],
        { Now: { Active: { } active, Totals: { } totals } } =>
        [
            new(text["RealtimeActive"], Format.Compact(active.Visitors), Before: text["RealtimeFiveMinutes"]),
            new(text["Visitors"], Format.Compact(totals.Visitors), Before: text["RealtimeHalfHour"]),
            new(text["Views"], Format.Compact(totals.Views), Before: text["RealtimeHalfHour"]),
        ],
        { Conversion: { Now: { } now } conversion, Report: { } report } => new ConversionPresenter(conversion, report.Definition, ChoicesOf(report), _request.Address, Format, text)
            .Readouts(now, _request.Before is not null).Select(static item => new PartReadout(item.Label, item.Value, item.Change, item.Rose, item.Before)),
        { Revenue: { Totals: { } now } } when part.Field is null => RevenueAt(board)!.Figures(now).Select(
            item => new PartReadout(item.Label, item.Value, Format.Change(item.Change), item.Change >= 0, item.Before)),
        { Property: { Numbers: { Count: > 0 } numbers } } => Property!.Figures(numbers).Select(static item => new PartReadout(item.Label, item.Value)),
        { Vitals.Summary: { } summary } when summary.First(item => item.Vital == part.Vital) is { Spread.Measured: > 0 } vital => [VitalReadout(vital)],
        _ => [],
    };

    private HeadlineMetric Metric => part.Figure == BoardFigure.Views ? HeadlineMetric.Views : HeadlineMetric.Visitors;

    private string FigureKey => PartNames.FigureKey(part.Figure, _request.Context.Site.Kind);

    private SavedReportChoices ChoicesOf(Storage.Configuration.SavedReport report) => new(_request.Address, _request.Context, report.Kind);

    private ReportAddress Section(SiteSection section) => _request.Address.On(section.Path(_request.Context));

    private RevenuePresenter? RevenueAt(ReportAddress address) => data.Revenue is { Currency: not null } revenue
        ? new(revenue, data.State(revenue), address, Format, text, _request.Context.Zone)
        : null;

    private RankItem[] Campaigns(FilterField field)
    {
        var total = Math.Max(1, data.Overview?.Headline?.Visitors ?? 1);
        return
        [
            .. data.Campaigns!.Rows.Select(row =>
            {
                var share = Math.Min(1, (double)row.Numbers.Visitors / total);
                return new RankItem(
                    row.Key.Values[0], Format.Number(row.Numbers.Visitors), Format.Percent(share), share, Href: Section(SiteSection.Campaigns).Narrow(field, row.Key.Values[0], null).Url);
            }),
        ];
    }

    private PartReadout Total(string key, long now, long? before) => Compared(text[key], Format.Compact(now), now, before, value => Format.Compact((long)value));

    private PartReadout Compared(string label, string shown, double? now, double? before, Func<double, string> words)
    {
        var change = HeadlineReadouts.ChangeOf(now, before);
        var description = _request.Before is null ? null : change is null ? text["NoComparison"].Value : text["ChangeFrom", words(before!.Value)].Value;
        return new(label, shown, Format.Change(change), change >= 0, description);
    }

    private PartReadout VitalReadout(Analytics.Vitals.VitalSummary now)
    {
        var names = new VitalNames(text, Format);
        var before = data.Vitals!.SummaryBefore?.FirstOrDefault(item => item.Vital == now.Vital)?.Spread.Typical;
        return Compared(text["PercentileP75"], names.Value(now.Vital, now.Spread.Typical), now.Spread.Typical, before, value => names.Value(now.Vital, value)) with
        {
            Note = names.Grade(now.Grade),
            NoteIcon = VitalNames.Icon(now.Grade),
        };
    }

    private SeriesChartModel? VitalChart()
    {
        var (names, vital) = (new VitalNames(text, Format), part.Vital!.Value);
        return new SeriesCharts(Format, board, text, _request.Context.Zone, _request.Now, _request.Scope.Range) { ValueText = value => names.Value(vital, value) }.OverRange(
            text["VitalPercentileOf", text["PercentileP75"].Value, VitalNames.Code(vital)],
            data.Vitals!.Series?.Select(static point => new ChartValue(point.At, point.Spread.Typical)).ToArray(),
            data.Vitals.SeriesBefore?.Select(static point => new ChartValue(point.At, point.Spread.Typical)).ToArray(),
            _request.Unit);
    }
}
