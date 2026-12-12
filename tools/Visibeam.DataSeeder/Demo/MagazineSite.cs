using Visibeam.DataSeeder.Sampling;

namespace Visibeam.DataSeeder.Demo;

internal static class MagazineSite
{
    private const int DaysBetweenArticles = 6;
    private const int MixingFactor = 27;
    private const double HalfLifeDays = 12;
    private const double LastingInterest = 0.015;

    private static readonly DemoPage _home = new("/", "Harbour Notes: slow stories from the coast");

    private static readonly Weighted<DemoPage> _sections = new(
    [
        (new("/places", "Places | Harbour Notes"), 5), (new("/food", "Food | Harbour Notes"), 6),
        (new("/people", "People | Harbour Notes"), 4), (new("/newsletter", "Newsletter | Harbour Notes"), 2),
    ]);

    private static readonly string[] _subjects =
    [
        "The last ferry pilot", "Salt, smoke and patience", "A harbour in winter", "How to read the tide", "The net menders", "Bread from the lighthouse",
        "Twelve bays by bicycle", "Letters to a boatyard", "What the fog keeps", "The oyster calendar", "Nine ways to cook mackerel", "A map of small islands",
        "The bookshop on the pier", "Learning to row at sixty", "Where the gulls go", "The village that moved",
    ];

    private static readonly string[] _angles = ["", "Part two: ", "Revisited: ", "In pictures: "];

    public static DemoSite Create() => new()
    {
        Key = "magazine",
        Name = "Harbour Notes",
        Domain = "harbour-notes.example",
        FirstVisitsPerDay = 240,
        LastVisitsPerDay = 420,
        WeekendFactor = 1.35,
        ReturningShare = 0.24,
        Hours = DayShape.Hours(DayShape.Evenings),
        Clients = DemoAudience.AtHome,
        Places = DemoAudience.Coastal,
        Moments =
        [
            new(24, 3, 4.5, new("https://www.reddit.com/r/longreads/")),
            new(95, 4, 0.4),
            new(260, 4, 2.4, new("https://www.facebook.com/")),
        ],
        Sources = new(
        [
            (new(null), 28), (new("https://www.google.com/"), 21), (new("https://www.facebook.com/"), 14), (new("https://t.co/harbour"), 5),
            (new("https://bsky.app/profile/harbour-notes.example"), 5), (new("https://www.reddit.com/r/longreads/"), 6), (new("https://www.bing.com/"), 3),
            (new("https://duckduckgo.com/"), 2), (new(null, "?utm_source=letter&utm_medium=email&utm_campaign=sunday-letter"), 12),
            (new("https://www.pinterest.com/pin/coast"), 3),
        ]),
        Journey = Visit,
    };

    private static IEnumerable<DemoStep> Visit(DemoVisit visit)
    {
        var random = visit.Random;
        var article = Article(visit);
        if (random.Chance(0.25))
        {
            yield return new(_home);
        }

        yield return new(article);
        var minutes = random.Geometric(0.22, 25);
        if (random.Chance(0.38))
        {
            yield return new(article, "read-to-end", new Dictionary<string, object> { ["minutes"] = minutes, ["article"] = article.Title });
        }

        for (var left = random.Geometric(0.66, 7) - 1; left > 0; left--)
        {
            yield return new(random.Chance(0.3) ? _sections.Pick(random) : Article(visit));
        }

        foreach (var step in Respond(visit, article))
        {
            yield return step;
        }
    }

    private static IEnumerable<DemoStep> Respond(DemoVisit visit, DemoPage article)
    {
        var random = visit.Random;
        if (random.Chance(0.05))
        {
            yield return new(article, "share", new Dictionary<string, object> { ["network"] = random.Chance(0.6) ? "copy link" : "messages" });
        }

        if (random.Chance(0.03))
        {
            yield return new(article, "newsletter-signup", new Dictionary<string, object> { ["placement"] = "article end" });
        }

        if (random.Chance(0.008))
        {
            var isYearly = random.Chance(0.4);
            yield return new(article, "membership-started", new Dictionary<string, object>
            {
                ["revenue"] = isYearly ? 45 : 5,
                ["currency"] = visit.Visitor.Place.Currency,
                ["yearly"] = isYearly,
            });
        }
    }

    private static DemoPage Article(DemoVisit visit)
    {
        var newest = _subjects.Length * _angles.Length;
        for (var age = (visit.DaysBeforeEnd + DaysBetweenArticles - 1) / DaysBetweenArticles; ; age++)
        {
            var days = (age * DaysBetweenArticles) - visit.DaysBeforeEnd;
            var interest = LastingInterest + (0.5 * Math.Pow(0.5, days / HalfLifeDays));
            if (age >= newest - 1 || visit.Random.Chance(interest))
            {
                return Page(Math.Max(0, newest - 1 - age));
            }
        }
    }

    private static DemoPage Page(int number)
    {
        var mixed = ((number * MixingFactor) + 1) % (_subjects.Length * _angles.Length);
        var title = $"{_angles[mixed / _subjects.Length]}{_subjects[mixed % _subjects.Length]}";
        var slug = title.ToLowerInvariant().Replace(",", "", StringComparison.Ordinal).Replace(":", "", StringComparison.Ordinal).Replace(' ', '-');
        return new($"/stories/{slug}", $"{title} | Harbour Notes");
    }
}
