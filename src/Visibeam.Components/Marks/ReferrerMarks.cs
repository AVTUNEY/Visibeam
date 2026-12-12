namespace Visibeam.Components.Marks;

internal static class ReferrerMarks
{
    private const string AnySite = "site";

    private static readonly (string Domain, string Mark)[] _known =
    [
        ("mail.google.com", "gmail"), ("gmail.", "gmail"), ("mail.yahoo.", "email"), ("outlook.", "outlook"), ("hotmail.", "outlook"),
        ("proton.me", "protonmail"), ("protonmail.", "protonmail"), ("mail.ru", "maildotru"), ("icloud.com", "icloud"),
        ("zoho.com", "zoho"), ("gmx.", "gmx"), ("web.de", "webdotde"), ("fastmail.com", "email"), ("gemini.google.com", "googlegemini"),
        ("chatgpt.com", "openai"), ("openai.com", "openai"), ("claude.ai", "claude"), ("perplexity.ai", "perplexity"),
        ("chat.mistral.ai", "mistralai"), ("chat.deepseek.com", "deepseek"), ("poe.com", "poe"), ("copilot.microsoft.com", "assistant"),
        ("meta.ai", "assistant"), ("grok.com", "assistant"), ("you.com", "assistant"), ("phind.com", "assistant"), ("google.", "google"),
        ("duckduckgo.com", "duckduckgo"), ("baidu.com", "baidu"), ("ecosia.org", "ecosia"), ("search.brave.com", "brave"),
        ("naver.com", "naver"), ("qwant.com", "qwant"), ("startpage.com", "startpage"), ("kagi.com", "kagi"), ("sogou.com", "sogou"),
        ("mojeek.com", "mojeek"), ("bing.com", "search"), ("yandex.", "search"), ("ya.ru", "search"), ("yahoo.com", "search"),
        ("yahoo.co.jp", "search"), ("seznam.cz", "search"), ("so.com", "search"), ("msn.com", "search"), ("ask.com", "search"),
        ("facebook.com", "facebook"), ("fb.com", "facebook"), ("fb.me", "facebook"), ("messenger.com", "messenger"),
        ("instagram.com", "instagram"), ("ig.com", "instagram"), ("x.com", "x"), ("twitter.com", "x"), ("t.co", "x"),
        ("linkedin.", "linkedin"), ("lnkd.in", "linkedin"), ("reddit.", "reddit"), ("redd.it", "reddit"), ("pinterest.", "pinterest"),
        ("pin.it", "pinterest"), ("tiktok.", "tiktok"), ("snapchat.", "snapchat"), ("bsky.app", "bluesky"), ("threads.net", "threads"),
        ("threads.com", "threads"), ("mastodon.social", "mastodon"), ("news.ycombinator.com", "ycombinator"), ("vk.com", "vk"),
        ("ok.ru", "odnoklassniki"), ("weibo.com", "sinaweibo"), ("tumblr.com", "tumblr"), ("quora.com", "quora"),
        ("whatsapp.com", "whatsapp"), ("t.me", "telegram"), ("telegram.org", "telegram"), ("discord.com", "discord"),
        ("youtube.", "youtube"), ("youtu.be", "youtube"), ("youtube-nocookie.com", "youtube"), ("twitch.", "twitch"),
        ("vimeo.com", "vimeo"), ("dailymotion.com", "dailymotion"), ("bilibili.com", "bilibili"), ("kick.com", "kick"),
        ("rutube.ru", "video"), ("amazon.", "amazon"), ("ebay.", "ebay"), ("etsy.com", "etsy"), ("aliexpress.", "aliexpress"),
        ("alibaba.com", "alibabadotcom"), ("target.com", "target"), ("newegg.com", "newegg"), ("allegro.pl", "allegro"),
        ("otto.de", "otto"), ("rakuten.", "rakuten"), ("walmart.com", "shopping"), ("bestbuy.com", "shopping"), ("temu.com", "shopping"),
        ("mercadolibre.", "shopping"), ("idealo.", "shopping"), ("github.com", "github"), ("medium.com", "medium"),
        ("substack.com", "substack"), ("producthunt.com", "producthunt"), ("stackoverflow.com", "stackoverflow"),
        ("wikipedia.org", "wikipedia"),
    ];

    public static IEnumerable<string> All => _known.Select(static item => item.Mark);

    public static string For(string hostname)
    {
        foreach (var (domain, mark) in _known)
        {
            if (Matches(hostname, domain))
            {
                return mark;
            }
        }

        return AnySite;
    }

    private static bool Matches(string hostname, string domain)
    {
        var start = domain[^1] == '.'
            ? hostname.IndexOf(domain, StringComparison.OrdinalIgnoreCase)
            : hostname.EndsWith(domain, StringComparison.OrdinalIgnoreCase) ? hostname.Length - domain.Length : -1;
        return start == 0 || (start > 0 && hostname[start - 1] == '.');
    }
}
