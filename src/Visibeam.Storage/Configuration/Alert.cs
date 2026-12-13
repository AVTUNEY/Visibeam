using Visibeam.Domain.Reporting;
using Visibeam.Domain.Signals;

namespace Visibeam.Storage.Configuration;

public sealed class Alert
{
    public Guid Id { get; init; }

    public Guid WorkspaceId { get; init; }

    public Guid SiteId { get; init; }

    public Guid RuleId { get; init; }

    public AlertMetric Metric { get; init; }

    public string? EventName { get; init; }

    public AlertTest Test { get; init; }

    public double? Threshold { get; init; }

    public AlertPeriod Unit { get; init; }

    public required string TimeZone { get; init; }

    public DateTimeOffset WindowFrom { get; init; }

    public DateTimeOffset WindowUntil { get; init; }

    public double Value { get; init; }

    public double? Typical { get; init; }

    public double? Low { get; init; }

    public double? High { get; init; }

    public DateTimeOffset FiredAt { get; init; }

    public DateTimeOffset? NotifiedAt { get; set; }

    public AlertCondition Condition => new(Metric, EventName, Test, Threshold, Unit);

    public DateRange Window() => new(WindowFrom, WindowUntil);

    public NormalRange? Normal() => Typical is { } typical && Low is { } low && High is { } high ? new(typical, low, high) : null;
}
