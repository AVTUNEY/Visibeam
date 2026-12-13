namespace Visibeam.Client;

public sealed record FunnelList
{
    public required IReadOnlyList<Funnel> Items { get; init; }
}
