using Visibeam.Analytics.Events;
using Visibeam.Domain.Signals;
using Visibeam.Storage.Configuration;

namespace Visibeam.Web.Api.Contracts;

internal sealed record AlertRuleDetails(
    Guid Id,
    AlertMetric Metric,
    string? Event,
    AlertTest Test,
    double? Threshold,
    AlertPeriod Period,
    string Zone,
    IReadOnlyList<Guid> Recipients,
    bool IsPaused,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static AlertRuleDetails Of(AlertRule rule) => new(
        rule.Id, rule.Metric, rule.EventName, rule.Test, rule.Threshold, rule.Unit, rule.TimeZone, rule.Recipients, rule.IsPaused, rule.CreatedAt, rule.UpdatedAt);
}
