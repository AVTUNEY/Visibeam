using System.Net;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Visibeam.Storage.Keys;
using Visibeam.Testing;
using Visibeam.Web.Api.Contracts;

namespace Visibeam.Web.Tests.Api;

[Trait("Category", "Docker")]
public sealed class ApiReportTests(TestDatabase database)
{
    private const string Days = "range=2026-03-10..2026-03-11";
    private static readonly Guid _second = Guid.CreateVersion7();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Overview_GivesTheNumbersOfThePeriodAndTheOneBefore()
    {
        await using var host = new WebHost(database);
        var (site, key) = await FillAsync(host);

        var answer = await ReadAsync(host, key, $"/sites/{site}/reports/overview?{Days}&zone=Asia/Tbilisi");

        var now = answer["now"]!;
        Assert.Equal((2, 2, 3, 1), ((int)now["visitors"]!, (int)now["visits"]!, (int)now["views"]!, (int)now["bounces"]!));
        Assert.Equal((0.5, 300.0, 1.5), ((double)now["bounceRate"]!, (double)now["visitSeconds"]!, (double)now["viewsPerVisit"]!));
        Assert.Equal(("2026-03-10T00:00:00+04:00", "2026-03-12T00:00:00+04:00", "Asia/Tbilisi"), Period(answer["period"]!));
        Assert.Equal(("2026-03-08T00:00:00+04:00", "2026-03-10T00:00:00+04:00", "Asia/Tbilisi"), Period(answer["comparedPeriod"]!));
        Assert.Equal(0, (int)answer["before"]!["visitors"]!);
        Assert.Null(answer["before"]!["bounceRate"]);
        Assert.True(answer["before"]!.AsObject().ContainsKey("bounceRate"));
    }

    [Fact]
    public async Task Series_HasAPointPerDayWithTheOffsetOfTheZone()
    {
        await using var host = new WebHost(database);
        var (site, key) = await FillAsync(host);

        var answer = await ReadAsync(host, key, $"/sites/{site}/reports/series?{Days}&zone=Asia/Tbilisi&unit=day&compare=none");

        Assert.Equal(["2026-03-10T00:00:00+04:00 2 3", "2026-03-11T00:00:00+04:00 0 0"], answer["points"]!.AsArray().Select(static point => $"{point!["at"]} {point["visitors"]} {point["views"]}"));
        Assert.Null(answer["pointsBefore"]);
        Assert.Null(answer["comparedPeriod"]);
    }

    [Fact]
    public async Task List_IsFilteredSortedAndPaged()
    {
        await using var host = new WebHost(database);
        var (site, key) = await FillAsync(host);

        var first = await ReadAsync(host, key, $"/sites/{site}/reports/lists/pages?{Days}&limit=1&sort=views");
        var second = await ReadAsync(host, key, $"/sites/{site}/reports/lists/pages?{Days}&limit=1&sort=views&page=2");
        var beyond = await ReadAsync(host, key, $"/sites/{site}/reports/lists/pages?{Days}&limit=1&page=9");
        var countries = await ReadAsync(host, key, $"/sites/{site}/reports/lists/countries?{Days}&f=path:is:/pricing");

        Assert.Equal(("/", 2, 2), (Value(first), (int)first["items"]![0]!["numbers"]!["views"]!, (int)first["total"]!));
        Assert.Equal("/pricing", Value(second));
        Assert.Empty(beyond["items"]!.AsArray());
        Assert.Equal(("GE", "Georgia", 1), (Value(countries), (string)countries["items"]![0]!["values"]![0]!["name"]!, (int)countries["items"]![0]!["numbers"]!["visitors"]!));
    }

    [Fact]
    public async Task Money_IsExactDecimalText()
    {
        await using var host = new WebHost(database);
        var (site, key) = await FillAsync(host);

        var revenue = await ReadAsync(host, key, $"/sites/{site}/reports/revenue?{Days}");
        var buyers = await ReadAsync(host, key, $"/sites/{site}/reports/revenue/buyers?{Days}&sort=amount");
        var nothing = await ReadAsync(host, key, $"/sites/{site}/reports/revenue?range=2025-01-01..2025-01-02");

        Assert.Equal(("EUR", "0.30", "0.15"), ((string)revenue["currency"]!, (string)revenue["now"]!["amount"]!, (string)revenue["now"]!["averageOrder"]!));
        Assert.Equal("0.30", (string)buyers["items"]![0]!["amount"]!);
        Assert.Null(nothing["currency"]);
        Assert.Null(nothing["now"]);
    }

    [Theory]
    [InlineData("range=2weeks", "is not a period")]
    [InlineData("range=7d&range=30d", "is not a period")]
    [InlineData("compare=before", "Possible are: previous, year, none")]
    [InlineData("zone=Mars/Base", "is not a time zone")]
    [InlineData("f=country=GE", "is not a filter")]
    [InlineData("f=country:is:GE&f=size:is:1", "\"size:is:1\" is not a filter")]
    [InlineData("p=event:number:is:total:many", "is not a filter")]
    [InlineData("match=some", "Possible are: all, any")]
    [InlineData("rnage=7d", "There is no parameter \"rnage\"")]
    [InlineData("segment=x", "could not be read")]
    [InlineData("segment=0198b2a0-0000-7000-8000-000000000000", "does not exist on this site")]
    [InlineData("f=path:is:%00", "cannot be used")]
    public async Task WrongParameters_AreRefusedWithAReason(string query, string reason)
    {
        await using var host = new WebHost(database);
        var (site, key) = await FillAsync(host);

        var (status, body) = await SendAsync(host, key, HttpMethod.Get, $"/sites/{site}/reports/overview?{query}");

        Assert.Equal((HttpStatusCode.BadRequest, "invalidRequest"), (status, (string)body!["code"]!));
        Assert.Contains(reason, (string)body["detail"]!, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("lists/pages?limit=0")]
    [InlineData("lists/pages?limit=201")]
    [InlineData("lists/pages?page=0")]
    [InlineData("lists/pages?sort=beauty")]
    [InlineData("lists/pages?order=up")]
    [InlineData("lists/colours")]
    [InlineData("breakdown?by=channel.colour")]
    [InlineData("breakdown?by=channel.channel")]
    [InlineData("comparison?compare=none")]
    [InlineData("comparison?range=all")]
    [InlineData("comparison?sort=visits")]
    [InlineData("explanation?compare=none")]
    [InlineData("series?unit=minute&range=30d")]
    [InlineData("series?unit=week")]
    [InlineData("journeys?steps=9")]
    [InlineData("attribution")]
    [InlineData("events/properties/values")]
    [InlineData("revenue/values?by=path")]
    [InlineData("vitals/values?by=event")]
    [InlineData("errors/issues?status=old")]
    public async Task WrongChoices_AreRefused(string path)
    {
        await using var host = new WebHost(database);
        var (site, key) = await FillAsync(host);

        var (status, body) = await SendAsync(host, key, HttpMethod.Get, $"/sites/{site}/reports/{path}");

        Assert.Equal((HttpStatusCode.BadRequest, 400), (status, (int)body!["status"]!));
    }

    private static string Value(JsonNode page) => (string)page["items"]![0]!["values"]![0]!["value"]!;

    private static (string From, string Until, string Zone) Period(JsonNode period) => ((string)period["from"]!, (string)period["until"]!, (string)period["zone"]!);

    private static async Task<JsonNode> ReadAsync(WebHost host, string key, string path)
    {
        var (status, body) = await SendAsync(host, key, HttpMethod.Get, path);
        Assert.True(status == HttpStatusCode.OK, $"{path}: {status} {body}");
        return body!;
    }

    private static async Task<(HttpStatusCode Status, JsonNode? Body)> SendAsync(WebHost host, string key, HttpMethod method, string path)
    {
        using var request = new HttpRequestMessage(method, $"/api/v1{path}");
        request.Headers.Add("Authorization", $"Bearer {key}");
        using var answer = await host.CreateVisitor().SendAsync(request, Token);
        Assert.True(answer.Headers.CacheControl!.NoStore);
        return (answer.StatusCode, JsonNode.Parse(await answer.Content.ReadAsStringAsync(Token)));
    }

    private async Task<(Guid Site, string Key)> FillAsync(WebHost host)
    {
        var site = await TestSite.CreateAsync(database);
        await site.StoreAsync(
            site.Events.View(0),
            site.Events.View(5, path: "/pricing"),
            site.Events.Custom(10, "purchase") with { Revenue = new(0.1m, "EUR") },
            site.Events.Custom(10, "purchase") with { Revenue = new(0.2m, "EUR") },
            site.Events.View(20, _second));
        var tenant = site.Tenant;
        var key = await host.Services.GetRequiredService<KeyService>().CreateAsync(tenant.PersonId, new("Reports", false, [tenant.Access.WorkspaceId], null), Token);
        return (tenant.SiteId, key.Key!);
    }
}
