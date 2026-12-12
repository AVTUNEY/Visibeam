using System.Buffers;

namespace Visibeam.Ingestion.Enrichment;

internal static class ChannelRules
{
    public static ParameterList PaidParameters { get; } = new(
        "gclid=", "gbraid=", "wbraid=", "dclid=", "msclkid=", "yclid=", "ttclid=", "twclid=", "li_fat_id=", "epik=", "rdt_cid=", "scid=",
        "sccid=", "tblci=", "ob_click_id=", "qclid=", "ad_id=", "aid=", "pc_id=", "utm_medium=cpc", "utm_medium=paid", "utm_source=google");

    public static SearchValues<string> PaidMediums { get; } = Any("paid", "ppc", "retargeting");

    public static SearchValues<string> ReferralMediums { get; } = Any("referral", "link", "app");

    public static DomainList Assistants { get; } = new(
        "chatgpt.com", "chat.openai.com", "claude.ai", "gemini.google.com", "copilot.microsoft.com", "perplexity.ai", "meta.ai", "chat.mistral.ai",
        "chat.deepseek.com", "grok.com", "you.com", "poe.com", "phind.com");

    public static DomainList SearchEngines { get; } = new(
        "google.", "bing.com", "duckduckgo.com", "search.yahoo.com", "yahoo.co.jp", "yandex.", "ya.ru", "baidu.com", "naver.com", "seznam.cz",
        "ecosia.org", "qwant.com", "startpage.com", "search.brave.com", "kagi.com", "sogou.com", "so.com", "msn.com", "ask.com", "mojeek.com");

    public static DomainList SocialNetworks { get; } = new(
        "facebook.com", "fb.com", "fb.me", "messenger.com", "instagram.com", "ig.com", "threads.net", "threads.com", "x.com", "twitter.com", "t.co",
        "linkedin.", "lnkd.in", "reddit.", "redd.it", "pinterest.", "pin.it", "tiktok.", "snapchat.", "bsky.app", "mastodon.social",
        "news.ycombinator.com", "vk.com", "ok.ru", "weibo.com", "tumblr.com", "quora.com", "whatsapp.com", "t.me", "discord.com");

    public static DomainList MailServices { get; } = new(
        "mail.google.com", "gmail.", "outlook.", "hotmail.", "mail.yahoo.", "proton.me", "protonmail.", "mail.ru", "icloud.com", "fastmail.com",
        "zoho.com", "gmx.", "web.de");

    public static DomainList Marketplaces { get; } = new(
        "amazon.", "ebay.", "etsy.com", "aliexpress.", "alibaba.com", "walmart.com", "target.com", "bestbuy.com", "newegg.com", "temu.com",
        "allegro.pl", "otto.de", "mercadolibre.", "rakuten.", "idealo.");

    public static DomainList VideoSites { get; } = new(
        "youtube.", "youtu.be", "youtube-nocookie.com", "twitch.", "vimeo.com", "dailymotion.com", "rutube.ru", "bilibili.com", "kick.com");

    private static SearchValues<string> Any(params ReadOnlySpan<string> values) => SearchValues.Create(values, StringComparison.OrdinalIgnoreCase);
}
