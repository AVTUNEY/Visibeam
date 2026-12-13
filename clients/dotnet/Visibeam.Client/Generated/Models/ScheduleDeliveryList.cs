namespace Visibeam.Client;

public sealed record ScheduleDeliveryList
{
    public required IReadOnlyList<ScheduleDelivery> Items { get; init; }
}
