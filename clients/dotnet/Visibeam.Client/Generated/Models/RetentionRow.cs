namespace Visibeam.Client;

public sealed record RetentionRow
{
    public required DateOnly Day { get; init; }

    public required long Visitors { get; init; }

    public required IReadOnlyList<RetentionReturn> Returned { get; init; }
}
