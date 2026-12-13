namespace Visibeam.Client;

public sealed record EventTotals
{
    public required long Events { get; init; }

    public required long Visitors { get; init; }

    public required long Visits { get; init; }

    public required long Names { get; init; }
}
