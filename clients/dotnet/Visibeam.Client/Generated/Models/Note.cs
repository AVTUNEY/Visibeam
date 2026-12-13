namespace Visibeam.Client;

public sealed record Note
{
    public required Guid Id { get; init; }

    public required string Text { get; init; }

    public required DateOnly Day { get; init; }

    public required DateTimeOffset At { get; init; }

    public required bool IsAllDay { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required DateTimeOffset UpdatedAt { get; init; }
}
