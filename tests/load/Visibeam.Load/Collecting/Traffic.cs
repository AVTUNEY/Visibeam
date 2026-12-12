using System.Globalization;
using System.Net.Mime;
using System.Text;

namespace Visibeam.Load.Collecting;

internal sealed class Traffic
{
    private const int ActiveVisitors = 8_000;
    private const int Pages = 2_000;
    private const int MostEventsPerVisit = 12;
    private const double MainSiteShare = 0.5;
    private const double CustomEventShare = 0.12;

    private static readonly string[] _userAgents =
    [
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36",
        "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.5 Safari/605.1.15",
        "Mozilla/5.0 (iPhone; CPU iPhone OS 18_5 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.5 Mobile/15E148 Safari/604.1",
        "Mozilla/5.0 (Linux; Android 15; Pixel 9) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Mobile Safari/537.36",
        "Mozilla/5.0 (X11; Linux x86_64; rv:142.0) Gecko/20100101 Firefox/142.0",
    ];

    private static readonly string[] _referrers = ["", "https://www.google.com/", "https://news.ycombinator.com/", "https://www.linkedin.com/feed/", ""];

    private readonly Random _random;
    private readonly IReadOnlyList<Guid> _sites;
    private readonly Visitor[] _visitors;

    public Traffic(IReadOnlyList<Guid> sites, int seed)
    {
        _random = new(seed);
        _sites = sites;
        _visitors = [.. Enumerable.Range(0, ActiveVisitors).Select(_ => Arrive())];
    }

    public HttpRequestMessage Next(string url)
    {
        var slot = _random.Next(_visitors.Length);
        if (_visitors[slot].IsDone)
        {
            _visitors[slot] = Arrive();
        }

        var visitor = _visitors[slot];
        var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(Payload(visitor), Encoding.UTF8, MediaTypeNames.Application.Json),
        };
        request.Headers.TryAddWithoutValidation("User-Agent", visitor.UserAgent);
        request.Headers.TryAddWithoutValidation("X-Forwarded-For", visitor.Address);
        return request;
    }

    private Visitor Arrive()
    {
        var site = _random.NextDouble() < MainSiteShare ? _sites[0] : _sites[_random.Next(_sites.Count)];
        var address = string.Create(CultureInfo.InvariantCulture, $"81.{_random.Next(1, 255)}.{_random.Next(256)}.{_random.Next(1, 255)}");
        return new(site, address, _userAgents[_random.Next(_userAgents.Length)], _random.Next(1, MostEventsPerVisit));
    }

    private string Payload(Visitor visitor)
    {
        var page = (int)(Pages * Math.Pow(_random.NextDouble(), 3));
        var referrer = visitor.TakeEvent() ? _referrers[_random.Next(_referrers.Length)] : "";
        var common = string.Create(
            CultureInfo.InvariantCulture,
            $"\"site\":\"{visitor.Site}\",\"id\":\"{Guid.CreateVersion7()}\",\"url\":\"https://load.example/section/page-{page}\",\"title\":\"Page {page}\",\"referrer\":\"{referrer}\",\"screen\":\"1920x1080\",\"language\":\"en-US\"");
        var kind = _random.NextDouble() < CustomEventShare
            ? $"\"kind\":\"event\",\"name\":\"scroll-depth\",\"properties\":{{\"percent\":{_random.Next(100)},\"section\":\"body\"}}"
            : "\"kind\":\"view\"";
        return $"{{{common},{kind}}}";
    }
}
