namespace Visibeam.Client;

public sealed record AttributionCredit
{
    public required string Source { get; init; }

    public required string Value { get; init; }

    public required long Visitors { get; init; }
}
