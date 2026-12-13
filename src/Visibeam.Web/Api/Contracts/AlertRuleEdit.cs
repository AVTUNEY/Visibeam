using Visibeam.Domain.Signals;

namespace Visibeam.Web.Api.Contracts;

internal sealed record AlertRuleEdit(
    AlertMetric Metric,
    AlertTest Test,
    AlertPeriod Period,
    string? Event = null,
    double? Threshold = null,
    IReadOnlyList<Guid>? Recipients = null,
    string? Zone = null)
{
    public AlertCondition ToCondition() => new(Metric, Event, Test, Threshold, Period);
}
