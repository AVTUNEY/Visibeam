namespace Visibeam.Client;

public sealed record HeatPage
{
    public required string Path { get; init; }

    public required long Count { get; init; }

    public required long Visits { get; init; }
}
