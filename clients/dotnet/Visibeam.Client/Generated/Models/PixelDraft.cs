namespace Visibeam.Client;

public sealed record PixelDraft
{
    public required string Name { get; init; }

    public string? Slug { get; init; }
}
