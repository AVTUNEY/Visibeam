using System.Buffers;
using Visibeam.Domain.Events;

namespace Visibeam.Ingestion.Enrichment;

internal static class ChannelClassifier
{
    public static Channel Classify(string? query, string? referrerDomain, string? source, string? medium)
    {
        if (query is null && referrerDomain is null)
        {
            return Channel.Unknown;
        }

        if (ChannelRules.PaidParameters.IsIn(query))
        {
            return Channel.PaidAds;
        }

        return FromMedium(source, medium) ?? FromReferrer(referrerDomain, medium, IsPaid(medium));
    }

    private static Channel? FromMedium(string? source, string? medium)
    {
        if (HasAny(medium, ChannelRules.ReferralMediums))
        {
            return Channel.Referral;
        }

        if (Has(medium, "affiliate"))
        {
            return Channel.Affiliate;
        }

        return Has(medium, "sms") || Has(source, "sms") ? Channel.Sms : null;
    }

    private static Channel FromReferrer(string? referrer, string? medium, bool isPaid)
    {
        if (ChannelRules.Assistants.Contains(referrer))
        {
            return Channel.Assistant;
        }

        if (ChannelRules.MailServices.Contains(referrer))
        {
            return Channel.Email;
        }

        if (ChannelRules.SearchEngines.Contains(referrer) || Has(medium, "organic"))
        {
            return isPaid ? Channel.PaidSearch : Channel.OrganicSearch;
        }

        if (ChannelRules.SocialNetworks.Contains(referrer))
        {
            return isPaid ? Channel.PaidSocial : Channel.OrganicSocial;
        }

        if (Has(medium, "mail"))
        {
            return Channel.Email;
        }

        if (ChannelRules.Marketplaces.Contains(referrer) || Has(medium, "shop"))
        {
            return isPaid ? Channel.PaidShopping : Channel.OrganicShopping;
        }

        if (ChannelRules.VideoSites.Contains(referrer) || Has(medium, "video"))
        {
            return isPaid ? Channel.PaidVideo : Channel.OrganicVideo;
        }

        return referrer is null ? Channel.Unknown : Channel.Referral;
    }

    private static bool IsPaid(string? medium) =>
        medium is ['p' or 'P', ..] || HasAny(medium, ChannelRules.PaidMediums);

    private static bool HasAny(string? value, SearchValues<string> candidates) => value is not null && value.AsSpan().ContainsAny(candidates);

    private static bool Has(string? value, string part) => value?.Contains(part, StringComparison.OrdinalIgnoreCase) == true;
}
