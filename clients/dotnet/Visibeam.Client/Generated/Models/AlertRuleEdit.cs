namespace Visibeam.Client;

public sealed record AlertRuleEdit
{
    public required string Metric { get; init; }

    public required string Test { get; init; }

    public required string Period { get; init; }

    public string? Event { get; init; }

    public double? Threshold { get; init; }

    public IReadOnlyList<Guid>? Recipients { get; init; }

    public string? Zone { get; init; }
}
