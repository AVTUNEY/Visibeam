namespace Visibeam.Client;

public sealed record ErrorTotals
{
    public required long Occurrences { get; init; }

    public required long Visits { get; init; }

    public required long Issues { get; init; }
}
