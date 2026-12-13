namespace Visibeam.Client;

public sealed record LinkedSessions
{
    public required IReadOnlyList<LinkedSession> Rows { get; init; }

    public required long Total { get; init; }
}
