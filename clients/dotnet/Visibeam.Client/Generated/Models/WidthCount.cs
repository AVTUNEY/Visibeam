namespace Visibeam.Client;

public sealed record WidthCount
{
    public required string Width { get; init; }

    public required long Visits { get; init; }
}
