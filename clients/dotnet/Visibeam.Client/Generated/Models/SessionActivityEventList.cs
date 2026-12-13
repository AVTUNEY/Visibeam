namespace Visibeam.Client;

public sealed record SessionActivityEventList
{
    public required IReadOnlyList<SessionActivityEvent> Items { get; init; }
}
