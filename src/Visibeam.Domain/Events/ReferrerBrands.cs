namespace Visibeam.Domain.Events;

public static class ReferrerBrands
{
    public static IReadOnlyList<ReferrerBrand> All { get; } =
    [
        new("Gmail", "mail.google.com", "com.google.android.gm"),
        new("Gemini", "gemini.google.com"),
        new("Google", "google."),
        new("Copilot", "copilot.microsoft.com"),
        new("Outlook", "outlook.", "hotmail."),
        new("Bing", "bing.com"),
        new("DuckDuckGo", "duckduckgo.com"),
        new("Yahoo", "yahoo."),
        new("Yandex", "yandex.", "ya.ru"),
        new("Baidu", "baidu.com"),
        new("Ecosia", "ecosia.org"),
        new("Brave", "search.brave.com", "brave.com"),
        new("ChatGPT", "chatgpt.com", "openai.com"),
        new("Claude", "claude.ai"),
        new("Perplexity", "perplexity.ai"),
        new("Facebook", "facebook.com", "fb.com", "fb.me"),
        new("Instagram", "instagram.com", "ig.com"),
        new("X", "x.com", "twitter.com", "t.co"),
        new("LinkedIn", "linkedin.", "lnkd.in"),
        new("Reddit", "reddit.", "redd.it"),
        new("Pinterest", "pinterest.", "pin.it"),
        new("TikTok", "tiktok."),
        new("Snapchat", "snapchat."),
        new("Threads", "threads.net", "threads.com"),
        new("Bluesky", "bsky.app"),
        new("Telegram", "t.me", "telegram.org"),
        new("WhatsApp", "whatsapp.com", "wa.me"),
        new("YouTube", "youtube.", "youtu.be"),
        new("Vimeo", "vimeo.com"),
        new("Twitch", "twitch."),
        new("Amazon", "amazon."),
        new("eBay", "ebay."),
        new("GitHub", "github.com"),
        new("Hacker News", "news.ycombinator.com"),
        new("Product Hunt", "producthunt.com"),
        new("Stack Overflow", "stackoverflow.com"),
        new("Wikipedia", "wikipedia.org"),
    ];

    public static string DomainOf(string value) => All.FirstOrDefault(brand => brand.Name == value)?.Domains[0] ?? value;
}
