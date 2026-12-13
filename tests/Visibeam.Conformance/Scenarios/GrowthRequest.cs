using Visibeam.Analytics.Attribution;

namespace Visibeam.Conformance.Scenarios;

public sealed record GrowthRequest(bool WantsCampaigns, string? Currency, Conversion? Conversion)
{
    public bool IsEmpty => !WantsCampaigns && Currency is null && Conversion is null;
}
