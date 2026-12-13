using Visibeam.Domain.Events;
using Visibeam.Ingestion.Events;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests.Behaviour;

internal static class BehaviourTraffic
{
    public const int Day = 24 * 60;

    public static readonly Guid Ada = Guid.Parse("a0000000-0000-0000-0000-000000000001");
    public static readonly Guid Bob = Guid.Parse("b0000000-0000-0000-0000-000000000001");
    public static readonly Guid Eve = Guid.Parse("e0000000-0000-0000-0000-000000000001");
    public static readonly Guid Kim = Guid.Parse("c0000000-0000-0000-0000-000000000001");

    public static async Task<TestSite> CreateAsync(TestDatabase database)
    {
        var site = await TestSite.CreateAsync(database);
        await site.StoreAsync(
            From(site.Events.View(0, Ada, "/"), "GE", "mobile"),
            From(site.Events.View(2, Ada, "/plans/pro"), "GE", "mobile"),
            From(Buy(site, 5, Ada, 20), "GE", "mobile"),
            From(Buy(site, 9, Ada, 90), "GE", "mobile"),
            From(site.Events.View(10, Bob, "/"), "DE", "desktop"),
            From(site.Events.View(13, Bob, "/blog"), "DE", "desktop"),
            From(site.Events.View(14, Bob, "/plans/free"), "DE", "desktop"),
            From(Buy(site, 80, Bob, 5), "DE", "desktop"),
            From(site.Events.View(20, Eve, "/plans/pro"), "DE", "desktop"),
            From(site.Events.View(25, Eve, "/"), "DE", "desktop"),
            From(site.Events.View(Day, Kim, "/"), null, null),
            From(site.Events.View(Day + 1, Kim, "/plans/pro"), null, null));
        return site;
    }

    private static CollectedEvent Buy(TestSite site, int minute, Guid session, int price) =>
        site.Events.Custom(minute, "buy", session) with { Properties = [new("price", PropertyKind.Number, null, price)] };

    private static CollectedEvent From(CollectedEvent item, string? country, string? device) =>
        item with { Visitor = item.Visitor with { Country = country, Device = device } };
}
