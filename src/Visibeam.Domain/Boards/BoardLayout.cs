namespace Visibeam.Domain.Boards;

public sealed record BoardLayout
{
    public const int MostParts = 30;

    public static BoardLayout Empty { get; } = new();

    public IReadOnlyList<BoardPart> Parts { get; init; } = [];
}
