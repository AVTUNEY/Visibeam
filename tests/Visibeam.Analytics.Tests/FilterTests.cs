using Visibeam.Analytics.Headline;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests;

public sealed class FilterTests(TestDatabase database)
{
    private static readonly Guid _ada = Guid.Parse("a0000000-0000-0000-0000-000000000001");
    private static readonly Guid _bob = Guid.Parse("b0000000-0000-0000-0000-000000000001");
    private static readonly Guid _cleo = Guid.Parse("c0000000-0000-0000-0000-000000000001");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(FilterField.Path, FilterOperator.Matches, "^/pric", 1)]
    [InlineData(FilterField.Path, FilterOperator.DoesNotMatch, "^/(pric|docs)", 2)]
    [InlineData(FilterField.EntryPage, FilterOperator.Is, "/", 2)]
    [InlineData(FilterField.EntryPage, FilterOperator.IsNot, "/", 1)]
    [InlineData(FilterField.ExitPage, FilterOperator.Is, "/thanks", 1)]
    [InlineData(FilterField.ExitPage, FilterOperator.Contains, "doc", 1)]
    [InlineData(FilterField.Event, FilterOperator.Is, "buy", 1)]
    [InlineData(FilterField.Event, FilterOperator.IsNot, "buy", 2)]
    [InlineData(FilterField.Event, FilterOperator.Contains, "u", 2)]
    [InlineData(FilterField.Channel, FilterOperator.Is, "1", 2)]
    [InlineData(FilterField.Channel, FilterOperator.Is, "11", 1)]
    public async Task Fields_SelectVisitors(FilterField field, FilterOperator filterOperator, string value, int visitors) =>
        Assert.Equal(visitors, await VisitorsAsync(FilterSet.Of(new ReportFilter(field, filterOperator, [value]))));

    [Theory]
    [InlineData(PropertyOwner.Event, "price", PropertyKind.Number, PropertyOperator.Above, "10", 1)]
    [InlineData(PropertyOwner.Event, "price", PropertyKind.Number, PropertyOperator.AtMost, "20.5", 1)]
    [InlineData(PropertyOwner.Event, "price", PropertyKind.Number, PropertyOperator.Below, "20.5", 0)]
    [InlineData(PropertyOwner.Event, "colour", PropertyKind.Text, PropertyOperator.Contains, "RE", 1)]
    [InlineData(PropertyOwner.Event, "colour", PropertyKind.Text, PropertyOperator.IsNot, "red", 0)]
    [InlineData(PropertyOwner.Event, "gift", PropertyKind.Boolean, PropertyOperator.Is, "true", 1)]
    [InlineData(PropertyOwner.Event, "tags", PropertyKind.List, PropertyOperator.Contains, "new", 1)]
    [InlineData(PropertyOwner.Event, "tags", PropertyKind.List, PropertyOperator.Contains, "ne", 0)]
    [InlineData(PropertyOwner.Event, "due", PropertyKind.Date, PropertyOperator.Before, "2026-03-11", 1)]
    [InlineData(PropertyOwner.Event, "due", PropertyKind.Date, PropertyOperator.After, "2026-03-10", 0)]
    [InlineData(PropertyOwner.Session, "plan", PropertyKind.Text, PropertyOperator.Is, "pro", 1)]
    [InlineData(PropertyOwner.Session, "plan", PropertyKind.Text, PropertyOperator.IsNot, "pro", 0)]
    public async Task Properties_SelectVisitors(PropertyOwner owner, string key, PropertyKind kind, PropertyOperator propertyOperator, string value, int visitors) =>
        Assert.Equal(visitors, await VisitorsAsync(new() { Properties = [new(owner, key, kind, propertyOperator, value)] }));

    [Fact]
    public async Task Match_CombinesWithAndOrOr()
    {
        var both = FilterSet.Of(
            new ReportFilter(FilterField.ExitPage, FilterOperator.Is, ["/thanks"]),
            new ReportFilter(FilterField.ExitPage, FilterOperator.Is, ["/docs"]));

        Assert.Equal(0, await VisitorsAsync(both));
        Assert.Equal(2, await VisitorsAsync(both with { MatchAny = true }));
    }

    [Fact]
    public async Task Bounces_CanBeLeftOut()
    {
        var site = await FillAsync();

        var result = await RunAsync(site, new() { ExcludeBounces = true });

        Assert.Equal(2, result.Visitors);
        Assert.Equal(0, result.Bounces);
    }

    [Fact]
    public async Task Cohort_KeepsVisitorsWhoDidTheAction()
    {
        var day = new DateRange(EventBuilder.Start.AddHours(-1), EventBuilder.Start.AddHours(1));
        var buyers = new CohortFilter(day, new(CohortActionKind.Event, "buy"), FilterSet.None);
        var readers = new CohortFilter(day, new(CohortActionKind.Page, "/docs"), FilterSet.Of(new ReportFilter(FilterField.Country, FilterOperator.Is, ["GE"])));

        Assert.Equal(1, await VisitorsAsync(new() { Cohort = buyers }));
        Assert.Equal(1, await VisitorsAsync(new() { Cohort = readers }));
        Assert.Equal(0, await VisitorsAsync(new() { Cohort = buyers with { Range = new(day.Until, day.Until.AddDays(1)) } }));
        Assert.Equal(0, await VisitorsAsync(new() { Cohort = buyers, Fields = [new(FilterField.ExitPage, FilterOperator.Is, ["/docs"])] }));
    }

    private static Task<HeadlineResult> RunAsync(TestSite site, FilterSet filters) =>
        site.QueryAsync(session => HeadlineQuery.RunAsync(session, site.Scope(filters), Token));

    private async Task<long> VisitorsAsync(FilterSet filters) => (await RunAsync(await FillAsync(), filters)).Visitors;

    private async Task<TestSite> FillAsync()
    {
        var site = await TestSite.CreateAsync(database);
        var arrival = site.Events.View(0, _bob, "/docs");
        await site.StoreAsync(
            site.Events.View(0, _ada, "/"),
            site.Events.View(1, _ada, "/pricing"),
            site.Events.Custom(2, "buy", _ada) with
            {
                Properties =
                [
                    new("price", PropertyKind.Number, null, 20.5m),
                    new("colour", PropertyKind.Text, "red"),
                    new("gift", PropertyKind.Boolean, "true"),
                    new("tags", PropertyKind.List, "[\"new\",\"sale\"]"),
                    new("due", PropertyKind.Date, null, Date: EventBuilder.Start),
                ],
            },
            site.Events.View(3, _ada, "/thanks"),
            arrival with { Page = arrival.Page with { Channel = Channel.Email } },
            site.Events.Custom(1, "subscribe", _bob),
            site.Events.Identify(2, "bob", _bob, new EventProperty("plan", PropertyKind.Text, "pro")),
            site.Events.View(0, _cleo, "/"));
        return site;
    }
}
