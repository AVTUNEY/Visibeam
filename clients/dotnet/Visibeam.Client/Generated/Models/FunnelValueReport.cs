namespace Visibeam.Client;

public sealed record FunnelValueReport
{
    public required Period Period { get; init; }

    public required IReadOnlyList<FunnelValue> Items { get; init; }
}
