namespace Visibeam.Client;

public sealed record LinkDraft
{
    public required string Name { get; init; }

    public required string Destination { get; init; }

    public string? Slug { get; init; }
}
