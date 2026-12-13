using Visibeam.Domain.Signals;

namespace Visibeam.Storage.Configuration;

public sealed class AlertRule
{
    public Guid Id { get; init; }

    public Guid WorkspaceId { get; init; }

    public Guid SiteId { get; init; }

    public AlertMetric Metric { get; set; }

    public string? EventName { get; set; }

    public AlertTest Test { get; set; }

    public double? Threshold { get; set; }

    public AlertPeriod Unit { get; set; }

    public required string TimeZone { get; set; }

    public Guid[] Recipients { get; set; } = [];

    public bool IsPaused { get; set; }

    public DateTimeOffset NextFrom { get; set; }

    public DateTimeOffset DueAt { get; set; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset UpdatedAt { get; set; }

    public AlertCondition Condition => new(Metric, EventName, Test, Threshold, Unit);
}
