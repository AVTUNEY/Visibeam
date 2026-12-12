namespace Visibeam.Components.Marks;

internal static class ReferrerMarks
{
    private const string AnySite = "site";

    private static readonly (string Domain, string Mark)[] _known =
    [
        ("mail.google.com", "gmail"), ("gemini.google.com", "googlegemini"), ("google.", "google"), ("duckduckgo.com", "duckduckgo"),
        ("baidu.com", "baidu"), ("ecosia.org", "ecosia"), ("search.brave.com", "brave"), ("bing.com", "search"), ("yandex.", "search"),
        ("facebook.com", "facebook"), ("fb.com", "facebook"), ("instagram.com", "instagram"), ("x.com", "x"), ("twitter.com", "x"), ("t.co", "x"),
        ("linkedin.com", "linkedin"), ("lnkd.in", "linkedin"), ("reddit.com", "reddit"), ("pinterest.", "pinterest"), ("youtube.com", "youtube"),
        ("youtu.be", "youtube"), ("tiktok.com", "tiktok"), ("snapchat.com", "snapchat"), ("bsky.app", "bluesky"), ("threads.net", "threads"),
        ("news.ycombinator.com", "ycombinator"), ("github.com", "github"), ("whatsapp.com", "whatsapp"), ("t.me", "telegram"),
        ("telegram.org", "telegram"), ("chatgpt.com", "openai"), ("openai.com", "openai"), ("claude.ai", "claude"), ("perplexity.ai", "perplexity"),
        ("outlook.", "outlook"), ("proton.me", "protonmail"), ("amazon.", "amazon"), ("etsy.com", "etsy"), ("ebay.", "ebay"),
        ("aliexpress.com", "aliexpress"), ("target.com", "target"), ("twitch.tv", "twitch"), ("medium.com", "medium"),
        ("substack.com", "substack"), ("producthunt.com", "producthunt"), ("stackoverflow.com", "stackoverflow"), ("wikipedia.org", "wikipedia"),
    ];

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
