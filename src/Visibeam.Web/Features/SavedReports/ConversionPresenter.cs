using Microsoft.Extensions.Localization;
using Visibeam.Analytics.Conversions;
using Visibeam.Components.Charts;
using Visibeam.Components.Figures;
using Visibeam.Components.Formatting;
using Visibeam.Domain.Behaviour;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.SavedReports;

internal sealed class ConversionPresenter(
    ConversionData data, SavedReportDefinition definition, SavedReportChoices choices, ReportAddress address, ReportFormat format, IStringLocalizer<Text> text)
{
    private readonly StepWords _words = new(text);
    private readonly ValueNames _names = new(text);

    private bool IsGoal => choices.Kind == SavedReportKind.Goal;

    public string FigureName(ConversionFigure figure) =>
        text[figure == ConversionFigure.Entered ? (IsGoal ? "Visitors" : "Entered") : IsGoal ? "Converted" : "Completed"];

    public IEnumerable<ConversionReadout> Readouts(ConversionTotals now, bool isCompared)
    {
        var before = data.Before;
        yield return Readout(text["ConversionRate"], now.Rate, before?.Rate, value => format.Percent(value, 1), isCompared, inPoints: true);
        foreach (var figure in SavedReportChoices.Figures)
        {
            var isEntered = figure == ConversionFigure.Entered;
            yield return Readout(
                FigureName(figure), isEntered ? now.Entered : now.Converted, isEntered ? before?.Entered : before?.Converted, Count, isCompared) with
            {
                Href = choices.Of(figure),
                IsCurrent = figure == choices.Figure,
            };
        }

        if (now.Completions is { } completions)
        {
            yield return Readout(text["Completions"], completions, before?.Completions, Count, isCompared);
        }

        yield return Readout(text["MedianTime"], now.MedianSeconds, before?.MedianSeconds, format.Duration, isCompared);
    }

    public ChartValue[]? Values(IReadOnlyList<ConversionPoint>? points) =>
        points?.Select(point => new ChartValue(point.At, choices.Figure == ConversionFigure.Entered ? point.Entered : point.Converted)).ToArray();

    public IReadOnlyList<StepBar> Steps()
    {
        var steps = data.Steps!;
        return [.. steps.Select((step, index) => Bar(definition.Steps[index], step.Visitors, index == 0 ? null : steps[index - 1].Visitors, steps[0].Visitors, step.MedianSeconds))];
    }

    public IReadOnlyList<TableColumn> Columns() =>
    [
        new(text[$"Field{choices.Field}"]),
        .. IsGoal
            ? [new(text["Visitors"], true), new(text["Converted"], true)]
            : definition.Steps.Select(static (step, index) => new TableColumn($"{index + 1}. {step.Value}", true)),
        new(text["ConversionRate"], true),
    ];

    public IReadOnlyList<TableRow> Rows() => [.. data.Rows!.Select(row => new TableRow(
        [
            Value(row.Value),
            .. row.Visitors.Select(visitors => new TableCell(format.Number(visitors))),
            new(format.Percent(Share(row.Visitors[^1], row.Visitors[0]), 1)),
        ],
        Share(row.Visitors[^1], row.Visitors[0]) ?? 0))];

    private StepBar Bar(ReportStep step, long visitors, long? before, long entered, long? median)
    {
        var lost = (before ?? visitors) - visitors;
        return new(step.Value, format.Number(visitors), format.Percent(Share(visitors, entered)), Share(visitors, entered) ?? 0)
        {
            IsEvent = step.Kind == CohortActionKind.Event,
            Detail = _words.Conditions(step),
            Loss = before is null or 0 ? null : lost == 0 ? text["StepNoLoss"].Value : text["StepLoss", format.Number(lost), format.Percent(Share(lost, before.Value))].Value,
            Wait = median is null ? null : text["StepWait", format.Duration(median)].Value,
        };
    }

    private TableCell Value(string value) => value.Length == 0
        ? new(text["NotSet"], IsQuiet: true)
        : new(_names.Of(choices.Field, value), address.Narrow(choices.Field, value, null).Url, ValueMarks.Of(choices.Field, value));

    private ConversionReadout Readout(string label, double? now, double? before, Func<double?, string> show, bool isCompared, bool inPoints = false)
    {
        var change = inPoints ? format.Points(now - before) : format.Change(HeadlineReadouts.ChangeOf(now, before));
        var description = change.Length == 0 ? text["NoComparison"].Value : text["ChangeFrom", show(before)].Value;
        return new(label, show(now), change, now >= before, isCompared ? description : null, null, false);
    }

    private string Count(double? value) => value is { } number ? format.Compact((long)number) : format.Number((double?)null);

    private static double? Share(long part, long whole) => whole == 0 ? null : (double)part / whole;
}
