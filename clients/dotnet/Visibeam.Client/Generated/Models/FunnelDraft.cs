namespace Visibeam.Client;

public sealed record FunnelDraft
{
    public required string Name { get; init; }

    public required IReadOnlyList<GoalStep> Steps { get; init; }

    public required int WindowMinutes { get; init; }

    public bool? IsStrict { get; init; }
}
