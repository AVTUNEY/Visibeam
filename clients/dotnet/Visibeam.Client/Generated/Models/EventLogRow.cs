namespace Visibeam.Client;

public sealed record EventLogRow
{
    public required Guid Id { get; init; }

    public required Guid SessionId { get; init; }

    public required DateTimeOffset At { get; init; }

    public required string? Name { get; init; }

    public required string Path { get; init; }

    public required string? Country { get; init; }

    public required string? City { get; init; }

    public required string? Browser { get; init; }

    public required string? Device { get; init; }

    public required long Properties { get; init; }
}
