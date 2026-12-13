namespace Visibeam.Client;

public sealed record SiteVisitors
{
    public required Guid SiteId { get; init; }

    public required long Visitors { get; init; }

    public required IReadOnlyList<long> HalfDays { get; init; }
}
