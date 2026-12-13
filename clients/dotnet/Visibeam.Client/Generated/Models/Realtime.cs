namespace Visibeam.Client;

public sealed record Realtime
{
    public required DateTimeOffset At { get; init; }

    public required long ActiveVisitors { get; init; }

    public required SessionTotals LastHalfHour { get; init; }

    public required IReadOnlyList<TrafficPoint> Minutes { get; init; }

    public required IReadOnlyList<RealtimeList> Lists { get; init; }

    public required IReadOnlyList<RealtimeEvent> Latest { get; init; }
}
