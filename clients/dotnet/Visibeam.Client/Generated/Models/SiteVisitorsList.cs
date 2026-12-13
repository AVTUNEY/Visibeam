namespace Visibeam.Client;

public sealed record SiteVisitorsList
{
    public required IReadOnlyList<SiteVisitors> Items { get; init; }
}
