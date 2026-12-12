using Visibeam.Domain.Events;
using Visibeam.Domain.Text;
using Visibeam.Ingestion.Events;

namespace Visibeam.Ingestion.Enrichment;

internal static class CampaignReader
{
    public static CampaignDetails Read(string query)
    {
        if (query.Length == 0)
        {
            return CampaignDetails.None;
        }

        var campaign = CampaignDetails.None;
        foreach (var range in query.AsSpan().Split('&'))
        {
            var pair = query.AsSpan(range);
            var separator = pair.IndexOf('=');
            if (separator > 0 && separator < pair.Length - 1)
            {
                campaign = Apply(campaign, pair[..separator], pair[(separator + 1)..]);
            }
        }

        return campaign;
    }

    private static CampaignDetails Apply(CampaignDetails campaign, ReadOnlySpan<char> key, ReadOnlySpan<char> value) => key switch
    {
        "utm_source" when campaign.Source is null => campaign with { Source = Campaign(value) },
        "utm_medium" when campaign.Medium is null => campaign with { Medium = Campaign(value) },
        "utm_campaign" when campaign.Name is null => campaign with { Name = Campaign(value) },
        "utm_content" when campaign.Content is null => campaign with { Content = Campaign(value) },
        "utm_term" when campaign.Term is null => campaign with { Term = Campaign(value) },
        "gclid" when campaign.GoogleClickId is null => campaign with { GoogleClickId = ClickId(value) },
        "fbclid" when campaign.MetaClickId is null => campaign with { MetaClickId = ClickId(value) },
        "msclkid" when campaign.MicrosoftClickId is null => campaign with { MicrosoftClickId = ClickId(value) },
        "ttclid" when campaign.TikTokClickId is null => campaign with { TikTokClickId = ClickId(value) },
        "li_fat_id" when campaign.LinkedInClickId is null => campaign with { LinkedInClickId = ClickId(value) },
        "twclid" when campaign.XClickId is null => campaign with { XClickId = ClickId(value) },
        _ => campaign,
    };

    private static string? Campaign(ReadOnlySpan<char> value) =>
        SafeText.Clean(PercentDecoder.DecodeQueryValue(value.ToString()), FieldLengths.Campaign);

    private static string? ClickId(ReadOnlySpan<char> value) =>
        SafeText.Clean(PercentDecoder.DecodeQueryValue(value.ToString()), FieldLengths.ClickId);
}
