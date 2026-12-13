namespace Visibeam.Client;

public sealed record BoardList
{
    public required IReadOnlyList<BoardDetails> Items { get; init; }
}
