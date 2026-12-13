namespace Visibeam.Client;

public sealed record RealtimeList
{
    public required string Kind { get; init; }

    public required IReadOnlyList<ValueVisitors> Items { get; init; }
}
