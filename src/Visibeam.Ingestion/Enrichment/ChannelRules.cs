using System.Buffers;

namespace Visibeam.Ingestion.Enrichment;

internal static class ChannelRules
{
    public static ParameterList PaidParameters { get; } = new(
        "ad_id=", "aid=", "dclid=", "epik=", "gclid=", "li_fat_id=", "msclkid=", "ob_click_id=", "pc_id=", "rdt_cid=", "scid=",
        "ttclid=", "twclid=", "utm_medium=cpc", "utm_medium=paid", "utm_medium=paid_social", "utm_source=google");

    public static SearchValues<string> PaidMediums { get; } = Any("ppc", "retargeting", "paid");

    public static SearchValues<string> ReferralMediums { get; } = Any("referral", "app", "link");

    public static DomainList Assistants { get; } = new("chatgpt.com", "claude.ai", "copilot.microsoft.com", "gemini.google.com", "meta.ai", "perplexity.ai");

    public static DomainList SearchEngines { get; } = new("baidu.com", "bing.com", "duckduckgo.com", "ecosia.org", "google.", "msn.com", "search.brave.com", "yandex.");

    public static DomainList SocialNetworks { get; } = new(
        "bsky.app", "facebook.com", "fb.com", "ig.com", "instagram.com", "linkedin.", "news.ycombinator.com", "pinterest.", "reddit.",
        "snapchat.", "t.co", "threads.net", "tiktok.", "twitter.com", "x.com");

    public static DomainList MailServices { get; } = new("gmail.", "hotmail.", "mail.yahoo.", "outlook.", "proton.me", "protonmail.");

    public static DomainList Marketplaces { get; } = new(
        "alibaba.com", "aliexpress.com", "amazon.", "bestbuy.com", "ebay.com", "etsy.com", "newegg.com", "target.com", "walmart.com");

    public static DomainList VideoSites { get; } = new("twitch.", "youtube.");

    private static SearchValues<string> Any(params ReadOnlySpan<string> values) => SearchValues.Create(values, StringComparison.OrdinalIgnoreCase);
}
