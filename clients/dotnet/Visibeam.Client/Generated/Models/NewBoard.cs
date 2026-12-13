namespace Visibeam.Client;

public sealed record NewBoard
{
    public required string Name { get; init; }

    public string? Description { get; init; }

    public IReadOnlyList<BoardItem>? Parts { get; init; }
}
