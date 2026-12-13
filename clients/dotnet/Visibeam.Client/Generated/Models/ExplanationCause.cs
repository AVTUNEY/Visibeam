namespace Visibeam.Client;

public sealed record ExplanationCause
{
    public required NamedValue Value { get; init; }

    public required long Now { get; init; }

    public required long Before { get; init; }

    public required long Difference { get; init; }

    public required double? ShareOfDifference { get; init; }
}
