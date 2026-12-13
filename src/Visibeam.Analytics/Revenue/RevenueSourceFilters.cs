using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Revenue;

internal static class RevenueSourceFilters
{
    private static readonly FilterField[] _sources =
    [
        FilterField.Referrer, FilterField.ReferrerBrand, FilterField.Channel, FilterField.EntryPage, FilterField.Query, FilterField.CampaignSource,
        FilterField.CampaignMedium, FilterField.CampaignName, FilterField.CampaignContent, FilterField.CampaignTerm,
    ];

    public static FilterSet Of(FilterSet filters) => new()
    {
        Fields = [.. filters.Fields.Where(static filter => _sources.Contains(filter.Field))],
        MatchAny = filters.MatchAny,
        Segment = filters.Segment is { } segment && Of(segment) is { IsEmpty: false } narrowed ? narrowed : null,
    };
}
