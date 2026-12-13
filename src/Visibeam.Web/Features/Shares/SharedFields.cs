using Visibeam.Analytics.Conversions;
using Visibeam.Analytics.Lists;
using Visibeam.Analytics.Revenue;
using Visibeam.Analytics.Vitals;
using Visibeam.Domain.Reporting;
using Visibeam.Domain.Sharing;
using Visibeam.Storage.Shares;

namespace Visibeam.Web.Features.Shares;

public static class SharedFields
{
    private static readonly FilterField[] _campaigns =
        [FilterField.CampaignSource, FilterField.CampaignMedium, FilterField.CampaignName, FilterField.CampaignContent, FilterField.CampaignTerm];

    private static readonly FilterField[] _everything = [.. Enum.GetValues<FilterField>().Where(static field => field != FilterField.DistinctId)];

    private static readonly FilterField[] _lists = [.. Enum.GetValues<ListKind>().Select(ListFields.Of)];

    public static IReadOnlyList<FilterField> Of(SharedView share)
    {
        var shown = share.Sections.SelectMany(ShownBy).ToHashSet();
        return [.. Enum.GetValues<FilterField>().Where(shown.Contains)];
    }

    private static IReadOnlyList<FilterField> ShownBy(ShareSection section) => section switch
    {
        ShareSection.Overview => _lists,
        ShareSection.Realtime => [FilterField.Path, FilterField.Referrer, FilterField.Country],
        ShareSection.Breakdown or ShareSection.Compare => _everything,
        ShareSection.Events => [FilterField.Event],
        ShareSection.Goals or ShareSection.Funnels => ConversionFields.All,
        ShareSection.Journeys => [FilterField.Path, FilterField.Event],
        ShareSection.Campaigns => _campaigns,
        ShareSection.Revenue => RevenueBreakdownQuery.Fields,
        ShareSection.Attribution => [FilterField.Path, FilterField.Event, FilterField.Referrer, .. _campaigns],
        ShareSection.Vitals => VitalsListQuery.Fields,
        _ => [],
    };
}
