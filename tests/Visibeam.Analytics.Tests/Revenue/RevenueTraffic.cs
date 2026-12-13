using Visibeam.Domain.Events;
using Visibeam.Ingestion.Events;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests.Revenue;

internal static class RevenueTraffic
{
    public static Guid Ada { get; } = Guid.Parse("a0000000-0000-0000-0000-000000000002");

    public static Guid Bob { get; } = Guid.Parse("b0000000-0000-0000-0000-000000000002");

    public static Guid Eve { get; } = Guid.Parse("e0000000-0000-0000-0000-000000000002");

    public static async Task<TestSite> CreateAsync(TestDatabase database)
    {
        var site = await TestSite.CreateAsync(database);
        await site.StoreAsync(
            View(site, 0, Ada, "GE", Channel.OrganicSearch, "google.com"),
            Order(site, 5, Ada, "GE", "purchase", 0.1m, "EUR"),
            Order(site, 6, Ada, "GE", "purchase", 0.2m, "EUR"),
            Order(site, 7, Ada, "GE", "donation", 1000, "USD"),
            View(site, 0, Bob, "AT", Channel.Unknown, null),
            View(site, 60, Bob, "AT", Channel.Referral, "partner.example"),
            Order(site, 61, Bob, "AT", "renewal", 99.9999m, "EUR"),
            View(site, 10, Eve, "AT", Channel.Referral, "partner.example"));
        return site;
    }

    private static CollectedEvent View(TestSite site, int minute, Guid visitor, string country, Channel channel, string? referrer) =>
        site.Events.View(minute, visitor, "/") with
        {
            Visitor = Visitor(country),
            Page = new() { Path = "/", Hostname = "shop.example", Channel = channel, ReferrerDomain = referrer },
        };

    private static CollectedEvent Order(TestSite site, int minute, Guid visitor, string country, string name, decimal amount, string currency) =>
        site.Events.Custom(minute, name, visitor) with { Visitor = Visitor(country), Revenue = new(amount, currency) };

    private static VisitorDetails Visitor(string country) => new() { Browser = "Chrome", Country = country, Region = $"{country}-1", City = "Springfield" };
}
