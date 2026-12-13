using Visibeam.Analytics.Events;
using Visibeam.Domain.Signals;
using Visibeam.Storage.Configuration;

namespace Visibeam.Web.Api.Contracts;

internal sealed record FiredAlert(
    Guid Id,
    Guid RuleId,
    AlertMetric Metric,
    string? Event,
    AlertTest Test,
    double? Threshold,
    Period Period,
    double Value,
    NormalRange? Normal,
    DateTimeOffset FiredAt,
    DateTimeOffset? NotifiedAt)
{
    public static FiredAlert Of(Alert alert)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(alert.TimeZone);
        return new(
            alert.Id,
            alert.RuleId,
            alert.Metric,
            alert.EventName,
            alert.Test,
            alert.Threshold,
            new(TimeZoneInfo.ConvertTime(alert.WindowFrom, zone), TimeZoneInfo.ConvertTime(alert.WindowUntil, zone), alert.TimeZone),
            alert.Value,
            alert.Normal(),
            alert.FiredAt,
            alert.NotifiedAt);
    }
}
