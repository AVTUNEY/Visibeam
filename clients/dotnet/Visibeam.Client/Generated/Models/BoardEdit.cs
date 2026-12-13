namespace Visibeam.Client;

public sealed record BoardEdit
{
    public required string Name { get; init; }

    public required IReadOnlyList<BoardItem> Parts { get; init; }

    public required DateTimeOffset BasedOn { get; init; }

    public string? Description { get; init; }
}
