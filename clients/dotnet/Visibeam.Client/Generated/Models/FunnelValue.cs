namespace Visibeam.Client;

public sealed record FunnelValue
{
    public required NamedValue Value { get; init; }

    public required IReadOnlyList<long> VisitorsPerStep { get; init; }
}
