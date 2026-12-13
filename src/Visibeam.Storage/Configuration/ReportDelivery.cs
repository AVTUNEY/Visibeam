namespace Visibeam.Storage.Configuration;

public sealed class ReportDelivery
{
    public Guid Id { get; init; }

    public Guid WorkspaceId { get; init; }

    public Guid SiteId { get; init; }

    public Guid ScheduleId { get; init; }

    public DateTimeOffset PeriodFrom { get; init; }

    public DateTimeOffset PeriodUntil { get; init; }

    public bool IsScheduled { get; init; }

    public int Recipients { get; init; }

    public DateTimeOffset SentAt { get; init; }
}
