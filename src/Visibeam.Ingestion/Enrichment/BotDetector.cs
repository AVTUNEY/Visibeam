using System.Buffers;

namespace Visibeam.Ingestion.Enrichment;

internal static class BotDetector
{
    private const int ShortestBrowserAgent = 20;

    private static readonly SearchValues<string> _tokens = SearchValues.Create(
        [
            "bot", "crawl", "spider", "slurp", "headless", "lighthouse", "pagespeed", "pingdom", "uptime", "monitor", "scrape", "fetch",
            "preview", "externalhit", "phantomjs", "puppeteer", "playwright", "selenium", "webdriver", "curl/", "wget/", "python",
            "java/", "okhttp", "go-http-client", "axios", "libwww", "httpclient", "http-client", "node-fetch", "undici", "ruby", "perl",
            "php/", "postman", "insomnia", "archive.org", "feedfetcher", "validator", "chatgpt-user", "claude-web", "gptbot",
        ],
        StringComparison.OrdinalIgnoreCase);

    public static bool IsBot(string? userAgent) =>
        userAgent is null || userAgent.Length < ShortestBrowserAgent || userAgent.AsSpan().ContainsAny(_tokens);
}
