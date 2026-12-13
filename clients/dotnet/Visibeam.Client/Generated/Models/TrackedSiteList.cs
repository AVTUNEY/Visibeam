namespace Visibeam.Client;

public sealed record TrackedSiteList
{
    public required IReadOnlyList<TrackedSite> Items { get; init; }
}
