namespace Visibeam.Client;

public sealed record ShareLinkList
{
    public required IReadOnlyList<ShareLink> Items { get; init; }
}
