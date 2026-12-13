using Visibeam.Domain.Events;

namespace Visibeam.Domain.Signals;

public sealed record AlertCondition(AlertMetric Metric, string? EventName, AlertTest Test, double? Threshold, AlertPeriod Unit)
{
    public bool HasEvent => Metric != AlertMetric.Event || EventName is { Length: > 0 and <= FieldLengths.EventName };

    public bool HasThreshold => Test == AlertTest.Unusual
        || (Threshold is { } limit && double.IsFinite(limit) && limit >= 0 && (Metric != AlertMetric.BounceRate || limit <= 1));

    public AlertCondition Cleaned() => this with
    {
        EventName = Metric == AlertMetric.Event ? EventName?.Trim() : null,
        Threshold = Test == AlertTest.Unusual ? null : Threshold,
    };

    public bool Fires(double value, NormalRange? normal) => Test switch
    {
        AlertTest.Above => value > Threshold,
        AlertTest.Below => value < Threshold,
        _ => normal is { } range && (value < range.Low || value > range.High),
    };
}
