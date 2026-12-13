using Microsoft.Extensions.Localization;
using Visibeam.Components.Formatting;
using Visibeam.Domain.Reporting;
using Visibeam.Domain.Signals;
using Visibeam.Domain.Sites;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Resources;

namespace Visibeam.Web.Features.Alerts;

public sealed class AlertWords(IStringLocalizer<Text> text, ReportFormat format, SiteKind site)
{
    public string Metric(AlertMetric metric, string? eventName) => metric switch
    {
        AlertMetric.Event => text["AlertEventNamed", eventName ?? ""],
        AlertMetric.Views => text[MetricNames.Views(site)],
        _ => text[metric.ToString()],
    };

    public string Rule(AlertCondition condition)
    {
        var metric = Metric(condition.Metric, condition.EventName);
        return condition.Test == AlertTest.Unusual
            ? text[$"AlertUnusual{condition.Unit}", metric]
            : text[$"Alert{condition.Test}", metric, Value(condition.Metric, condition.Threshold), text[$"AlertIn{condition.Unit}"]];
    }

    public string Value(AlertMetric metric, double? value) =>
        metric == AlertMetric.BounceRate ? format.Percent(value, 1) : format.Number((long)Math.Round(value ?? 0));

    public string Expected(AlertCondition condition, NormalRange? normal) => normal is { } range
        ? text["AlertNormal", Value(condition.Metric, Math.Ceiling(Scaled(condition.Metric, range.Low)) / Scale(condition.Metric)), Value(condition.Metric, Math.Floor(Scaled(condition.Metric, range.High)) / Scale(condition.Metric))]
        : text["AlertLimit", Value(condition.Metric, condition.Threshold)];

    public string Window(DateRange window, AlertPeriod unit) => unit == AlertPeriod.Day
        ? format.Moment(window.From, BucketUnit.Day)
        : $"{format.Moment(window.From, BucketUnit.Hour)} – {format.Time(window.Until)}";

    private static double Scaled(AlertMetric metric, double value) => value * Scale(metric);

    private static double Scale(AlertMetric metric) => metric == AlertMetric.BounceRate ? 1000 : 1;
}
