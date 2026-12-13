using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Visibeam.Domain.Reporting;
using Visibeam.Domain.Sharing;
using Visibeam.Testing;
using Visibeam.Web.Features.Reports;
using Visibeam.Web.Features.Shares;

namespace Visibeam.Web.Tests.Shares;

[Trait("Category", "Docker")]
public sealed partial class SharePagesTests(TestDatabase database)
{
    private const string SitePattern = "/w/{Slug}/{SiteId:guid}";

    private static readonly string[] _shared =
    [
        "", "/realtime", "/breakdown", "/compare", "/events", "/goals", "/funnels", "/journeys", "/retention", "/campaigns", "/revenue", "/attribution", "/vitals",
        "/lists/{Kind}",
    ];

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task EveryPageAndDownloadOfASite_IsRefusedUnlessItIsListedHere()
    {
        await using var host = new WebHost(database);
        var site = await ShareSite.CreateAsync(database);
        var share = await site.ShareAsync();
        var client = host.CreateVisitor();
        var patterns = Patterns(host).Where(static pattern => pattern.StartsWith(SitePattern, StringComparison.OrdinalIgnoreCase))
            .Select(static pattern => pattern[SitePattern.Length..]).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        Assert.True(patterns.Length > _shared.Length + 8);

        foreach (var pattern in patterns)
        {
            var path = Fill(pattern);
            Assert.Equal((pattern, _shared.Contains(pattern) ? HttpStatusCode.OK : HttpStatusCode.NotFound), (pattern, await StatusAsync(client, share + path)));
            Assert.Equal((pattern, HttpStatusCode.Redirect), (pattern, await StatusAsync(client, Paths.Overview(site.Tenant.Access.Slug, site.Tenant.SiteId) + path)));
        }
    }

    [Fact]
    public async Task EveryPage_OutsideASiteIsNoPartOfAShare()
    {
        await using var host = new WebHost(database);
        var share = await (await ShareSite.CreateAsync(database)).ShareAsync();
        var client = host.CreateVisitor();

        foreach (var pattern in Patterns(host).Where(static pattern => pattern.StartsWith("/w/{Slug}", StringComparison.OrdinalIgnoreCase) && !pattern.Contains("{SiteId", StringComparison.OrdinalIgnoreCase)))
        {
            Assert.Equal((pattern, HttpStatusCode.NotFound), (pattern, await StatusAsync(client, $"{share}{Fill(pattern)}")));
        }
    }

    [Fact]
    public async Task Sections_ThatTheOwnerDidNotChooseDoNotExist()
    {
        await using var host = new WebHost(database);
        var site = await ShareSite.CreateAsync(database);
        var share = await site.ShareAsync(TestShares.Everything with { Sections = [ShareSection.Events, ShareSection.Goals] });
        var client = host.CreateVisitor();
        using var root = await client.GetAsync(share, Token);

        Assert.Equal(HttpStatusCode.Redirect, root.StatusCode);
        Assert.EndsWith($"{share}/events", root.Headers.Location!.OriginalString, StringComparison.Ordinal);
        var page = await client.GetStringAsync($"{share}/events", Token);
        Assert.Contains($"{share}/goals", page, StringComparison.Ordinal);
        foreach (var path in _shared.Except(["", "/events", "/goals"]).Select(Fill))
        {
            Assert.Equal((path, HttpStatusCode.NotFound), (path, await StatusAsync(client, share + path)));
            Assert.DoesNotContain($"\"{share}{path}\"", page, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Pages_NameNothingThatTheOwnerDidNotRelease()
    {
        await using var host = new WebHost(database);
        var site = await ShareSite.CreateAsync(database);
        var share = await site.ShareAsync();
        var client = host.CreateVisitor();
        string[] secrets =
        [
            ShareSite.OtherSite, ShareSite.Person, ShareSite.HiddenValue, ShareSite.HiddenGoal, ShareSite.Workspace.ToLowerInvariant(), $"{ShareSite.Visitor}", "/sessions", "/settings",
            "/audiences", "/export/", "=\"/w/", "data-command", "note-dialog", "__RequestVerificationToken", "document.cookie",
        ];
        string[] queries =
        [
            "",
            "&event=buy",
            $"&event=buy&property=text.{ShareSite.HiddenKey}",
            "&by=distinctid",
            "&f=distinctid:is:nobody",
            $"&p=event:text:is:{ShareSite.HiddenKey}:other",
            $"&p=session:text:is:{ShareSite.HiddenKey}:other",
            $"&segment={Guid.NewGuid()}",
        ];

        foreach (var path in _shared.Select(Fill))
        {
            foreach (var query in queries)
            {
                var page = await client.GetStringAsync($"{share}{path}?{ShareSite.Days}{query}", Token);
                Assert.Contains("Shop", page, StringComparison.Ordinal);
                Assert.All(secrets, secret => Assert.DoesNotContain(secret, page, StringComparison.OrdinalIgnoreCase));
            }
        }
    }

    [Fact]
    public async Task Numbers_AreThoseOfTheOwner()
    {
        await using var host = new WebHost(database);
        var site = await ShareSite.CreateAsync(database);
        var share = await site.ShareAsync();
        var (visitor, owner) = (host.CreateVisitor(), host.CreateVisitor(await TestPeople.SignInAsync(database, site.Tenant)));
        var compared = 0;
        foreach (var path in _shared.Except(["/realtime", "/goals", "/events", "/revenue"]).Select(Fill))
        {
            var address = $"{path}?{ShareSite.Days}&f=device:isnot:tablet";
            var theirs = Numbers(await owner.GetStringAsync(Paths.Overview(site.Tenant.Access.Slug, site.Tenant.SiteId) + address, Token));
            var shown = Numbers(await visitor.GetStringAsync(share + address, Token));

            Assert.Equal((path, string.Join('|', theirs)), (path, string.Join('|', shown)));
            compared += shown.Length;
        }

        Assert.True(compared > 100, $"{compared}");

        foreach (var ignored in new[] { "f=distinctid:is:nobody", $"p=event:text:is:{ShareSite.HiddenKey}:nothing", "p=session:text:is:plan:nothing", $"cohort={Guid.NewGuid()}" })
        {
            Assert.Equal(
                Numbers(await visitor.GetStringAsync($"{share}?{ShareSite.Days}", Token)), Numbers(await visitor.GetStringAsync($"{share}?{ShareSite.Days}&{ignored}", Token)));
        }

        var events = Numbers(await visitor.GetStringAsync($"{share}/events?{ShareSite.Days}&event=buy", Token));
        Assert.Equal(["Events1noearlierdata", "Visitors1noearlierdata", "Visits1noearlierdata"], events[..3]);

        var goals = await visitor.GetStringAsync($"{share}/goals?{ShareSite.Days}", Token);
        Assert.Contains("33.3%", goals, StringComparison.Ordinal);
        Assert.Contains("40", string.Join('|', Numbers(await visitor.GetStringAsync($"{share}/revenue?{ShareSite.Days}", Token))), StringComparison.Ordinal);
    }

    [Fact]
    public async Task FixedPeriodAndForbiddenFilters_IgnoreTheAddress()
    {
        await using var host = new WebHost(database);
        var site = await ShareSite.CreateAsync(database);
        var client = host.CreateVisitor();
        var free = await site.ShareAsync();
        var narrow = await site.ShareAsync(TestShares.Everything with { AllowsFilters = false, Range = "12m" });

        var all = await client.GetStringAsync(narrow, Token);
        var tried = await client.GetStringAsync($"{narrow}?{ShareSite.Days}&f=path:is:%2Fpricing&bounces=hidden&compare=none", Token);

        Assert.Equal(Numbers(all), Numbers(tried));
        Assert.DoesNotContain("filter-dialog", tried, StringComparison.Ordinal);
        Assert.DoesNotContain("period-menu", tried, StringComparison.Ordinal);
        Assert.DoesNotContain("f=path", tried, StringComparison.Ordinal);
        var filtered = await client.GetStringAsync($"{free}?{ShareSite.Days}&f=path:is:%2Fpricing", Token);
        Assert.NotEqual(Numbers(await client.GetStringAsync($"{free}?{ShareSite.Days}", Token)), Numbers(filtered));
        Assert.Contains("filter-dialog", filtered, StringComparison.Ordinal);
        Assert.DoesNotContain("audience-menu", filtered, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Filters_OfferOnlyWhatTheChosenSectionsShow()
    {
        await using var host = new WebHost(database);
        var site = await ShareSite.CreateAsync(database);
        var client = host.CreateVisitor();
        var retention = await site.ShareAsync(TestShares.Everything with { Sections = [ShareSection.Retention] });
        var events = await site.ShareAsync(TestShares.Everything with { Sections = [ShareSection.Events, ShareSection.Retention] });
        const string Narrowed = $"{ShareSite.Days}&f=path:is:%2Fpricing&f=query:contains:token";

        var page = await client.GetStringAsync($"{retention}/retention?{Narrowed}", Token);
        Assert.DoesNotContain("filter-dialog", page, StringComparison.Ordinal);
        Assert.DoesNotContain("/pricing", page, StringComparison.Ordinal);
        Assert.Equal(Numbers(await client.GetStringAsync($"{retention}/retention?{ShareSite.Days}", Token)), Numbers(page));

        var choices = FieldOption().Matches(await client.GetStringAsync($"{events}/events?{Narrowed}", Token)).Select(static match => match.Groups[1].Value).ToArray();
        Assert.Contains(nameof(FilterField.Event), choices);
        Assert.Empty(choices.Intersect(Enum.GetNames<FilterField>()).Except([nameof(FilterField.Event)]));
    }

    [Theory]
    [InlineData(ShareSection.Retention, "")]
    [InlineData(ShareSection.Events, "Event")]
    [InlineData(ShareSection.Journeys, "Path,Event")]
    [InlineData(ShareSection.Realtime, "Path,Referrer,Country")]
    public async Task Suggestions_ComeFromTheChosenSectionsOnly(ShareSection section, string expected)
    {
        await using var host = new WebHost(database);
        var site = await ShareSite.CreateAsync(database);
        var slug = (await site.ShareAsync(TestShares.Everything with { Sections = [section] })).Split('/')[^1];
        await using var scope = host.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var context = await services.GetRequiredService<SiteContexts>().OpenAsync(
            new ShareVisit(new TestShares(database).Directory, new(database.Sessions, TimeProvider.System)) { Token = slug }, Token);
        var address = ReportAddress.Parse(new($"https://localhost/s/{slug}?{ShareSite.Days}"));
        var offered = new List<FilterField>();
        foreach (var field in Enum.GetValues<FilterField>())
        {
            var isOffered = context!.Limit(address).Shows(field);
            Assert.True(isOffered || (await services.GetRequiredService<ValueSuggestions>().FindAsync(context, address, field, "", Token)).Count == 0, $"{field}");
            offered.AddRange(isOffered ? [field] : []);
        }

        Assert.Equal(expected, string.Join(',', offered));
        Assert.Equal(
            offered.Contains(FilterField.Path),
            (await services.GetRequiredService<ValueSuggestions>().FindAsync(context!, address, FilterField.Path, "", Token)).Any(static value => value.Value == "/pricing"));
    }

    private static IEnumerable<string> Patterns(WebHost host) => host.Services.GetRequiredService<EndpointDataSource>().Endpoints
        .OfType<RouteEndpoint>().Select(static endpoint => endpoint.RoutePattern.RawText ?? "").Select(static pattern => $"/{pattern.TrimStart('/')}");

    private static string Fill(string pattern) => Parameter().Replace(pattern, static match => match.Value.Contains(":guid", StringComparison.Ordinal)
        ? $"{ShareSite.Visitor}"
        : match.Value.Equals("{kind}", StringComparison.OrdinalIgnoreCase) ? "pages" : "any");

    private static string[] Numbers(string page) =>
        [.. Figure().Matches(page).Select(static match => Markup().Replace(match.Value, "").Trim()).Where(static text => text.Any(char.IsDigit))];

    private static async Task<HttpStatusCode> StatusAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path, Token);
        return response.StatusCode;
    }

    [GeneratedRegex("<option value=\"([^\"]*)\"")]
    private static partial Regex FieldOption();

    [GeneratedRegex("\\{[^}]+\\}")]
    private static partial Regex Parameter();

    [GeneratedRegex("<(td|th)[ >].*?</\\1>|class=\"readout\".*?</(a|div)>", RegexOptions.Singleline)]
    private static partial Regex Figure();

    [GeneratedRegex("<[^>]*>|class=\"readout\"[^>]*>|\\s+")]
    private static partial Regex Markup();
}
