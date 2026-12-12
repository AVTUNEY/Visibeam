using Visibeam.Domain.Events;

namespace Visibeam.Ingestion.Events;

public sealed record PageDetails
{
    public required string Path { get; init; }

    public string? Query { get; init; }

    public string? Hostname { get; init; }

    public string? Title { get; init; }

    public string? ReferrerDomain { get; init; }

    public string? ReferrerPath { get; init; }

    public string? ReferrerQuery { get; init; }

    public CampaignDetails Campaign { get; init; } = CampaignDetails.None;

    public Channel Channel { get; init; }
}
