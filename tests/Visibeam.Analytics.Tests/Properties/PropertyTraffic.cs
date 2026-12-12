using Visibeam.Domain.Events;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests.Properties;

internal static class PropertyTraffic
{
    public static readonly Guid Ada = Guid.Parse("a0000000-0000-0000-0000-000000000001");
    public static readonly Guid Bob = Guid.Parse("b0000000-0000-0000-0000-000000000001");

    public static async Task<TestSite> FillAsync(TestDatabase database)
    {
        var site = await TestSite.CreateAsync(database);
        await site.StoreAsync(
            site.Events.View(0, Ada, "/shop") with { Properties = [new("price", PropertyKind.Number, null, 999)] },
            site.Events.Custom(1, "buy", Ada) with { Properties = Purchase("red", 10, "[\"new\",\"sale\"]", gift: true, EventBuilder.Start) },
            site.Events.Custom(2, "buy", Ada) with { Properties = Purchase("red", 20.5m, "[\"sale\"]", gift: false, EventBuilder.Start.AddHours(12)) },
            site.Events.Custom(130, "buy", Bob) with { Properties = Purchase("blue", 40, "[]", gift: false, EventBuilder.Start.AddDays(2)) },
            site.Events.Custom(131, "subscribe", Bob) with { Properties = [new("price", PropertyKind.Text, "free"), new("plan", PropertyKind.Text, null)] },
            site.Events.Custom(132, "plain", Bob),
            site.Events.Identify(3, "ada", Ada, new("plan", PropertyKind.Text, "pro"), new("seats", PropertyKind.Number, null, 3)),
            site.Events.Identify(133, "bob", Bob, new EventProperty("plan", PropertyKind.Text, "free")));
        return site;
    }

    private static EventProperty[] Purchase(string colour, decimal price, string tags, bool gift, DateTimeOffset due) =>
    [
        new("price", PropertyKind.Number, null, price),
        new("colour", PropertyKind.Text, colour),
        new("tags", PropertyKind.List, tags),
        new("gift", PropertyKind.Boolean, gift ? "true" : "false"),
        new("due", PropertyKind.Date, null, Date: due),
    ];
}
