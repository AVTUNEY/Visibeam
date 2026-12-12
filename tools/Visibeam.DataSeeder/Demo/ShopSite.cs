using Visibeam.DataSeeder.Sampling;

namespace Visibeam.DataSeeder.Demo;

internal static class ShopSite
{
    private const double DollarRate = 1.08;
    private const double PoundRate = 0.86;
    private const double LariRate = 2.95;

    private static readonly DemoPage _home = new("/", "Saba Ceramics | Handmade tableware from Tbilisi");
    private static readonly DemoPage _cart = new("/cart", "Your cart | Saba Ceramics");
    private static readonly DemoPage _checkout = new("/checkout", "Checkout | Saba Ceramics");
    private static readonly DemoPage _thanks = new("/checkout/thank-you", "Thank you | Saba Ceramics");

    private static readonly Weighted<DemoPage> _categories = new(
    [
        (new("/plates", "Plates | Saba Ceramics"), 26),
        (new("/bowls", "Bowls | Saba Ceramics"), 22),
        (new("/cups", "Cups and mugs | Saba Ceramics"), 30),
        (new("/vases", "Vases | Saba Ceramics"), 12),
        (new("/gifts", "Gift sets | Saba Ceramics"), 10),
    ]);

    private static readonly Weighted<Product> _products = new(
    [
        (new("wine-cup-terracotta", "Terracotta wine cup", "cups", 24), 15), (new("espresso-pair", "Espresso pair", "cups", 32), 11),
        (new("morning-mug", "Morning mug", "cups", 28), 13), (new("speckled-dinner-plate", "Speckled dinner plate", "plates", 38), 12),
        (new("breakfast-plate", "Breakfast plate", "plates", 29), 8), (new("serving-platter", "Serving platter", "plates", 74), 5),
        (new("ramen-bowl", "Ramen bowl", "bowls", 36), 9), (new("salad-bowl", "Salad bowl", "bowls", 58), 7),
        (new("mezze-set", "Mezze bowl set", "bowls", 64), 6), (new("bud-vase", "Bud vase", "vases", 22), 6),
        (new("tall-vase", "Tall vase", "vases", 86), 3), (new("table-for-two", "Table for two", "gifts", 145), 4),
        (new("housewarming-set", "Housewarming set", "gifts", 210), 2),
    ]);

    private static readonly Weighted<DemoPage> _information = new(
    [
        (new("/about", "Our workshop | Saba Ceramics"), 5),
        (new("/delivery", "Delivery and returns | Saba Ceramics"), 6),
        (new("/care", "Caring for your ceramics | Saba Ceramics"), 3),
        (new("/contact", "Contact | Saba Ceramics"), 2),
    ]);

    public static DemoSite Create() => new()
    {
        Key = "shop",
        Name = "Saba Ceramics",
        Domain = "saba-ceramics.example",
        FirstVisitsPerDay = 130,
        LastVisitsPerDay = 340,
        WeekendFactor = 1.2,
        ReturningShare = 0.32,
        Hours = DayShape.Hours(DayShape.Evenings),
        Clients = DemoAudience.AtHome,
        Places = DemoAudience.Regional,
        Moments =
        [
            new(42, 7, 3.2, new(null, "?utm_source=newsletter&utm_medium=email&utm_campaign=autumn-sale&utm_content=hero")),
            new(118, 3, 0.18),
            new(210, 5, 1.7, new("https://www.instagram.com/", "?utm_source=instagram&utm_medium=social&utm_campaign=studio-tour")),
        ],
        Sources = new(
        [
            (new(null), 34), (new("https://www.google.com/"), 24), (new("https://www.instagram.com/"), 13),
            (new("https://www.facebook.com/"), 6), (new("https://www.pinterest.com/pin/handmade-tableware"), 7),
            (new("https://www.google.com/", "?utm_source=google&utm_medium=cpc&utm_campaign=tableware-search&gclid=Cj0KCQjw"), 8),
            (new(null, "?utm_source=newsletter&utm_medium=email&utm_campaign=monthly-letter"), 4),
            (new("https://www.etsy.com/shop/saba"), 2), (new("https://chatgpt.com/"), 2),
        ]),
        Journey = Visit,
    };

    private static IEnumerable<DemoStep> Visit(DemoVisit visit)
    {
        var random = visit.Random;
        var product = _products.Pick(random);
        yield return new(random.Chance(0.45) ? _home : random.Chance(0.5) ? product.Page : _categories.Pick(random));
        if (random.Chance(0.4))
        {
            yield break;
        }

        for (var looked = random.Geometric(0.42, 8); looked > 0; looked--)
        {
            yield return new(_categories.Pick(random));
            product = _products.Pick(random);
            yield return new(product.Page);
        }

        if (random.Chance(0.12))
        {
            yield return new(_information.Pick(random));
        }

        if (random.Chance(0.2))
        {
            foreach (var step in Order(visit, product))
            {
                yield return step;
            }
        }
        else if (random.Chance(0.04))
        {
            yield return new(_home, "newsletter-signup", new Dictionary<string, object> { ["placement"] = "footer" });
        }
    }

    private static IEnumerable<DemoStep> Order(DemoVisit visit, Product product)
    {
        var random = visit.Random;
        var quantity = random.Geometric(0.6, 6);
        var currency = visit.Visitor.Place.Currency;
        var price = Math.Round(product.Price * (decimal)Rate(currency), 2);
        yield return new(product.Page, "add-to-cart", new Dictionary<string, object>
        {
            ["product"] = product.Name,
            ["category"] = product.Category,
            ["price"] = price,
            ["quantity"] = quantity,
        });
        yield return new(_cart);
        if (random.Chance(0.45))
        {
            yield break;
        }

        yield return new(_checkout);
        yield return new(_checkout, "checkout-started", new Dictionary<string, object> { ["items"] = quantity });
        if (random.Chance(0.35))
        {
            yield break;
        }

        visit.Visitor.Identity ??= $"customer-{random.Next(10_000, 99_999)}";
        yield return new(_thanks, Identity: visit.Visitor.Identity, Properties: new Dictionary<string, object> { ["customer_type"] = "registered" });
        yield return new(_thanks);
        yield return new(_thanks, "purchase", new Dictionary<string, object>
        {
            ["revenue"] = price * quantity,
            ["currency"] = currency,
            ["items"] = quantity,
            ["gift_wrap"] = random.Chance(0.2),
            ["payment"] = random.Chance(0.7) ? "card" : "bank transfer",
        });
    }

    private static double Rate(string currency) => currency switch
    {
        "USD" => DollarRate,
        "GBP" => PoundRate,
        "GEL" => LariRate,
        _ => 1,
    };
}
