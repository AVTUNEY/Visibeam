using System.Globalization;
using Visibeam.DataSeeder.Sampling;

namespace Visibeam.DataSeeder.Demo;

internal static class ProductSite
{
    private const int FirstCustomerNumber = 1_000;
    private const int LastCustomerNumber = 1_900;

    private static readonly DemoPage _home = new("/", "Fernly: calm project planning");
    private static readonly DemoPage _pricing = new("/pricing", "Pricing | Fernly");
    private static readonly DemoPage _signUp = new("/signup", "Create your account | Fernly");
    private static readonly DemoPage _welcome = new("/app/welcome", "Welcome | Fernly");

    private static readonly Weighted<DemoPage> _documentation = new(
    [
        (new("/docs", "Documentation | Fernly"), 16), (new("/docs/getting-started", "Getting started | Fernly docs"), 18),
        (new("/docs/projects", "Projects | Fernly docs"), 10), (new("/docs/templates", "Templates | Fernly docs"), 8),
        (new("/docs/api", "API overview | Fernly docs"), 13), (new("/docs/api/authentication", "API authentication | Fernly docs"), 9),
        (new("/docs/webhooks", "Webhooks | Fernly docs"), 7), (new("/docs/import", "Importing projects | Fernly docs"), 6),
        (new("/docs/permissions", "Roles and permissions | Fernly docs"), 5), (new("/docs/limits", "Limits | Fernly docs"), 3),
    ]);

    private static readonly Weighted<DemoPage> _marketing = new(
    [
        (_pricing, 30), (new("/features/timelines", "Timelines | Fernly"), 16), (new("/features/workload", "Workload | Fernly"), 11),
        (new("/integrations", "Integrations | Fernly"), 12), (new("/customers", "Customers | Fernly"), 7), (new("/changelog", "Changelog | Fernly"), 9),
        (new("/blog/estimates-that-hold", "Estimates that hold | Fernly blog"), 8), (new("/blog/quiet-mondays", "Quiet Mondays | Fernly blog"), 5),
    ]);

    private static readonly Weighted<DemoPage> _application = new(
    [
        (new("/app/projects", "Projects | Fernly"), 40), (new("/app/timeline", "Timeline | Fernly"), 25), (new("/app/inbox", "Inbox | Fernly"), 22),
        (new("/app/settings", "Settings | Fernly"), 6), (new("/app/billing", "Billing | Fernly"), 4),
    ]);

    private static readonly Weighted<(string Plan, decimal Price)> _plans = new([(("Starter", 12), 55), (("Team", 49), 34), (("Business", 149), 11)]);

    public static DemoSite Create() => new()
    {
        Key = "product",
        Name = "Fernly",
        Domain = "fernly.example",
        FirstVisitsPerDay = 90,
        LastVisitsPerDay = 260,
        WeekendFactor = 0.32,
        ReturningShare = 0.55,
        Hours = DayShape.Hours(DayShape.OfficeHours),
        Clients = DemoAudience.AtWork,
        Places = DemoAudience.Worldwide,
        Moments =
        [
            new(71, 4, 3.8, new("https://news.ycombinator.com/")),
            new(160, 2, 0.25),
        ],
        Sources = new(
        [
            (new(null), 44), (new("https://www.google.com/"), 22), (new("https://github.com/fernly"), 8), (new("https://www.linkedin.com/feed/"), 6),
            (new("https://stackoverflow.com/questions/project-planning"), 4), (new("https://www.reddit.com/r/projectmanagement/"), 4),
            (new("https://chatgpt.com/"), 4), (new("https://www.perplexity.ai/"), 2), (new("https://www.youtube.com/watch"), 2),
            (new("https://www.google.com/", "?utm_source=google&utm_medium=cpc&utm_campaign=project-planning&gclid=EAIaIQob"), 4),
            (new(null, "?utm_source=partner-atlas&utm_medium=affiliate&utm_campaign=spring-partners"), 1),
        ]),
        Journey = Visit,
    };

    private static IEnumerable<DemoStep> Visit(DemoVisit visit) =>
        visit.Visitor.Identity is not null && visit.Random.Chance(0.8) ? Work(visit) : visit.Random.Chance(0.4) ? Read(visit) : Evaluate(visit);

    private static IEnumerable<DemoStep> Work(DemoVisit visit)
    {
        var random = visit.Random;
        yield return new(_application.Pick(random));
        yield return new(_application.Values[0], Identity: visit.Visitor.Identity, Properties: new Dictionary<string, object>
        {
            ["plan"] = _plans.Pick(random).Plan,
            ["seats"] = random.Geometric(0.2, 60),
        });
        for (var left = random.Geometric(0.18, 25); left > 0; left--)
        {
            yield return random.Chance(0.25)
                ? new(_application.Pick(random), "task-completed", new Dictionary<string, object> { ["on_time"] = random.Chance(0.8) })
                : new(_application.Pick(random));
        }
    }

    private static IEnumerable<DemoStep> Read(DemoVisit visit)
    {
        var random = visit.Random;
        var page = _documentation.Pick(random);
        yield return new(page);
        for (var left = random.Geometric(0.45, 9) - 1; left > 0; left--)
        {
            page = _documentation.Pick(random);
            yield return new(page);
        }

        if (random.Chance(0.07))
        {
            yield return new(page, "docs-feedback", new Dictionary<string, object> { ["helpful"] = random.Chance(0.82), ["page"] = page.Path });
        }
    }

    private static IEnumerable<DemoStep> Evaluate(DemoVisit visit)
    {
        var random = visit.Random;
        yield return new(random.Chance(0.7) ? _home : _marketing.Pick(random));
        if (random.Chance(0.43))
        {
            yield break;
        }

        for (var left = random.Geometric(0.4, 7); left > 0; left--)
        {
            yield return new(_marketing.Pick(random));
        }

        if (random.Chance(0.16))
        {
            foreach (var step in SignUp(visit))
            {
                yield return step;
            }
        }
    }

    private static IEnumerable<DemoStep> SignUp(DemoVisit visit)
    {
        var random = visit.Random;
        var (plan, price) = _plans.Pick(random);
        yield return new(_signUp);
        if (random.Chance(0.4))
        {
            yield break;
        }

        visit.Visitor.Identity ??= $"account-{random.Next(FirstCustomerNumber, LastCustomerNumber)}";
        yield return new(_signUp, "signup", new Dictionary<string, object> { ["plan"] = plan, ["trial"] = random.Chance(0.7) });
        yield return new(_welcome, Identity: visit.Visitor.Identity, Properties: new Dictionary<string, object>
        {
            ["plan"] = plan,
            ["company_size"] = random.Geometric(0.05, 400),
            ["newsletter"] = random.Chance(0.5),
        });
        yield return new(_welcome);
        if (random.Chance(0.35))
        {
            yield return new(_welcome, "subscription-started", new Dictionary<string, object>
            {
                ["revenue"] = price,
                ["currency"] = visit.Visitor.Place.Currency == "USD" ? "USD" : "EUR",
                ["plan"] = plan,
                ["renews_at"] = visit.Day.AddMonths(1).ToString("yyyy-MM-dd'T00:00:00Z'", CultureInfo.InvariantCulture),
            });
        }
    }
}
