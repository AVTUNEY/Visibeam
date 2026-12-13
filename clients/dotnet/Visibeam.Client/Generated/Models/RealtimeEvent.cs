namespace Visibeam.Client;

public sealed record RealtimeEvent
{
    public required Guid Id { get; init; }

    public required Guid SessionId { get; init; }

    public required DateTimeOffset At { get; init; }

    public required string Kind { get; init; }

    public required string? Name { get; init; }

    public required string Path { get; init; }

    public required SessionVisitor Visitor { get; init; }
}
