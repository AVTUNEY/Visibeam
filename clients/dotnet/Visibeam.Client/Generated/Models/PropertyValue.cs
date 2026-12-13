namespace Visibeam.Client;

public sealed record PropertyValue
{
    public required string Name { get; init; }

    public required string Kind { get; init; }

    public required string? Text { get; init; }

    public required double? Number { get; init; }

    public required DateTimeOffset? Date { get; init; }
}
