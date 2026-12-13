namespace Visibeam.Client;

public sealed record SessionTotals
{
    public required long Visitors { get; init; }

    public required long Visits { get; init; }

    public required long Views { get; init; }

    public required long Events { get; init; }

    public required long Countries { get; init; }
}
