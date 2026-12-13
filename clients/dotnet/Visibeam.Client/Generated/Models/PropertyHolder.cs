namespace Visibeam.Client;

public sealed record PropertyHolder
{
    public required Guid Id { get; init; }

    public required Guid SessionId { get; init; }

    public required DateTimeOffset At { get; init; }

    public required string? EventName { get; init; }

    public required string? Path { get; init; }

    public required IReadOnlyList<PropertyValue> Properties { get; init; }
}
