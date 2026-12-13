namespace Visibeam.Client;

public sealed record ScheduleDelivery
{
    public required Guid Id { get; init; }

    public required Guid ScheduleId { get; init; }

    public required DateTimeOffset From { get; init; }

    public required DateTimeOffset Until { get; init; }

    public required bool IsScheduled { get; init; }

    public required int Recipients { get; init; }

    public required DateTimeOffset SentAt { get; init; }
}
