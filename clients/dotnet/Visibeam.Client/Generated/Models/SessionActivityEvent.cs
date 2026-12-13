namespace Visibeam.Client;

public sealed record SessionActivityEvent
{
    public required Guid Id { get; init; }

    public required Guid VisitId { get; init; }

    public required DateTimeOffset At { get; init; }

    public required string Kind { get; init; }

    public required string? Name { get; init; }

    public required string Path { get; init; }

    public required string? Referrer { get; init; }

    public required IReadOnlyList<PropertyValue> Properties { get; init; }
}
