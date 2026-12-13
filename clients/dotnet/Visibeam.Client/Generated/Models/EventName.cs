namespace Visibeam.Client;

public sealed record EventName
{
    public required string Name { get; init; }

    public required long Events { get; init; }

    public required long Visitors { get; init; }
}
