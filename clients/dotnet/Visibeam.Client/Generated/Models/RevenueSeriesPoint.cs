namespace Visibeam.Client;

public sealed record RevenueSeriesPoint
{
    public required DateTimeOffset At { get; init; }

    public required decimal Amount { get; init; }

    public required long Orders { get; init; }
}
