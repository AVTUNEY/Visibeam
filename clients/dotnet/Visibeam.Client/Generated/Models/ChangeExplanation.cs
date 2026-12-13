namespace Visibeam.Client;

public sealed record ChangeExplanation
{
    public required Period Period { get; init; }

    public required Period ComparedPeriod { get; init; }

    public required string Metric { get; init; }

    public required long Now { get; init; }

    public required long Before { get; init; }

    public required long Difference { get; init; }

    public required double NormalVariation { get; init; }

    public required bool HasMoved { get; init; }

    public required IReadOnlyList<ExplanationCause> Causes { get; init; }
}
