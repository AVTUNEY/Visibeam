using Visibeam.Domain.Events;
using Visibeam.Ingestion.Events;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests;

internal static class BreakdownTraffic
{
    public static async Task<TestSite> CreateAsync(TestDatabase database)
    {
        var site = await TestSite.CreateAsync(database);
        var (ada, bob, eve) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        await site.StoreAsync(
            View(site, 0, ada, "/a", "Chrome", "Batumi", "GE", Channel.OrganicSearch, "www.google.com"),
            View(site, 3, ada, "/b", "Chrome", "Batumi", "GE", Channel.Unknown, ""),
            site.Events.Custom(4, "buy", ada) with { Visitor = Visitor("Chrome", "Batumi", "GE"), Page = new() { Path = "/b", Hostname = "shop.example" } },
            View(site, 0, bob, "/a", "Safari", "Vienna", "AT", Channel.Unknown, ""),
            View(site, 60, bob, "/a", "Safari", "Vienna", "AT", Channel.OrganicSocial, "lm.facebook.com"),
            View(site, 62, bob, "/a", "Safari", "Vienna", "AT", Channel.Unknown, ""),
            View(site, 0, eve, "/c", "Chrome", "Vienna", "US", Channel.Referral, "partner.example"));
        return site;
    }

    public static CollectedEvent View(
        TestSite site, int minute, Guid visitor, string path, string browser, string city, string country, Channel channel, string referrer) =>
        site.Events.View(minute, visitor, path) with
        {
            Visitor = Visitor(browser, city, country),
            Page = new() { Path = path, Hostname = "shop.example", Channel = channel, ReferrerDomain = referrer.Length == 0 ? null : referrer },
        };

    private static VisitorDetails Visitor(string browser, string city, string country) =>
        new() { Browser = browser, City = city, Country = country, Region = $"{country}-1", Device = "desktop", Language = "ka-GE" };
}
