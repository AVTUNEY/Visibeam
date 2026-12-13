using System.Globalization;
using Visibeam.Domain.Signals;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Signals;

namespace Visibeam.Web.Features.Alerts;

public sealed class AlertForm
{
    private const int Hundred = 100;

    public AlertMetric Metric { get; set; } = AlertMetric.Visitors;

    public string EventName { get; set; } = "";

    public AlertTest Test { get; set; } = AlertTest.Unusual;

    public string Threshold { get; set; } = "";

    public AlertPeriod Unit { get; set; } = AlertPeriod.Day;

    public HashSet<Guid> Recipients { get; init; } = [];

    public AlertCondition Condition => new(Metric, EventName, Test, Limit, Unit);

    private double? Limit =>
        double.TryParse(Threshold.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var typed)
            ? Metric == AlertMetric.BounceRate ? typed / Hundred : typed
            : null;

    public static AlertForm From(AlertRule rule) => new()
    {
        Metric = rule.Metric,
        EventName = rule.EventName ?? "",
        Test = rule.Test,
        Threshold = (rule.Metric == AlertMetric.BounceRate ? rule.Threshold * Hundred : rule.Threshold)?.ToString("0.####", CultureInfo.InvariantCulture) ?? "",
        Unit = rule.Unit,
        Recipients = [.. rule.Recipients],
    };

    public AlertRuleDraft ToDraft() => new(Condition, Recipients);
}
