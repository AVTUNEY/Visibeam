namespace Visibeam.Ingestion.Events;

public sealed record CampaignDetails
{
    public static CampaignDetails None { get; } = new();

    public string? Source { get; init; }

    public string? Medium { get; init; }

    public string? Name { get; init; }

    public string? Content { get; init; }

    public string? Term { get; init; }

    public string? GoogleClickId { get; init; }

    public string? MetaClickId { get; init; }

    public string? MicrosoftClickId { get; init; }

    public string? TikTokClickId { get; init; }

    public string? LinkedInClickId { get; init; }

    public string? XClickId { get; init; }
}
