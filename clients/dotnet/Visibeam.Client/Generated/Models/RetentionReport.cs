namespace Visibeam.Client;

public sealed record RetentionReport
{
    public required Period Period { get; init; }

    public required IReadOnlyList<RetentionRow> Items { get; init; }
}
