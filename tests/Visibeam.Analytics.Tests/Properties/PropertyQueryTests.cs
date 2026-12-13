using Visibeam.Analytics.Properties;
using Visibeam.Analytics.Querying;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests.Properties;

public sealed class PropertyQueryTests(TestDatabase database)
{
    private static readonly PropertySubject _buy = PropertySubject.Events("buy");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Names_AreCountedPerKind()
    {
        var site = await PropertyTraffic.FillAsync(database);

        var all = await site.QueryAsync(session => PropertyNamesQuery.RunAsync(session, site.Scope(), PropertySubject.Events(null), Token));
        var visitors = await site.QueryAsync(session => PropertyNamesQuery.RunAsync(session, site.Scope(), PropertySubject.Sessions, Token));

        Assert.Equal(
            [
                new("colour", PropertyKind.Text, 3), new("due", PropertyKind.Date, 3), new("gift", PropertyKind.Boolean, 3), new("price", PropertyKind.Number, 3),
                new("tags", PropertyKind.List, 3), new("plan", PropertyKind.Text, 1), new("price", PropertyKind.Text, 1),
            ],
            all);
        Assert.Equal([new("plan", PropertyKind.Text, 2), new("seats", PropertyKind.Number, 1)], visitors);
    }

    [Fact]
    public async Task Totals_CountEventsNamesAndValues()
    {
        var site = await PropertyTraffic.FillAsync(database);

        Assert.Equal(new(4, 6, 17), await site.QueryAsync(session => PropertyTotalsQuery.RunAsync(session, site.Scope(), PropertySubject.Events(null), Token)));
        Assert.Equal(new(2, 2, 3), await site.QueryAsync(session => PropertyTotalsQuery.RunAsync(session, site.Scope(), PropertySubject.Sessions, Token)));
    }

    [Theory]
    [InlineData("colour", PropertyKind.Text, "red 2, blue 1", 3)]
    [InlineData("gift", PropertyKind.Boolean, "false 2, true 1", 3)]
    [InlineData("tags", PropertyKind.List, "sale 2, new 1", 3)]
    [InlineData("price", PropertyKind.Number, "10 1, 20.5 1, 40 1", 3)]
    [InlineData("due", PropertyKind.Date, "2026-03-10 1, 2026-03-11 1, 2026-03-12 1", 3)]
    public async Task Values_AreCounted(string name, PropertyKind kind, string expected, int total)
    {
        var site = await PropertyTraffic.FillAsync(database);
        var scope = site.Scope() with { TimeZone = "Asia/Tbilisi" };

        var breakdown = await site.QueryAsync(session => PropertyBreakdownQuery.RunAsync(session, scope, _buy, new(name, kind), 10, Token));

        Assert.Equal(expected, string.Join(", ", breakdown.Rows.Select(static row => $"{row.Value} {row.Count}")));
        Assert.Equal(total, breakdown.Total);
        Assert.Equal(breakdown.Rows.Count, breakdown.DistinctValues);
    }

    [Theory]
    [InlineData("colour", PropertyKind.Text, "", "red, blue")]
    [InlineData("colour", PropertyKind.Text, " LU ", "blue")]
    [InlineData("colour", PropertyKind.Text, "%", "")]
    [InlineData("price", PropertyKind.Number, "0", "10, 20.5, 40")]
    [InlineData("tags", PropertyKind.List, "a", "sale")]
    [InlineData("due", PropertyKind.Date, "03-11", "2026-03-11")]
    [InlineData("gift", PropertyKind.Boolean, "t", "true")]
    public async Task Values_AreFoundByTyping(string name, PropertyKind kind, string typed, string expected)
    {
        var site = await PropertyTraffic.FillAsync(database);
        var scope = site.Scope() with { TimeZone = "Asia/Tbilisi" };

        Assert.Equal(expected, string.Join(", ", await site.QueryAsync(session => PropertyValueQuery.RunAsync(session, scope, _buy, new(name, kind), typed, 10, Token))));
    }

    [Fact]
    public async Task MissingText_IsEmpty()
    {
        var site = await PropertyTraffic.FillAsync(database);

        var breakdown = await site.QueryAsync(session =>
            PropertyBreakdownQuery.RunAsync(session, site.Scope(), PropertySubject.Events("subscribe"), new("plan", PropertyKind.Text), 10, Token));

        Assert.Equal([new("", 1)], breakdown.Rows);
    }

    [Fact]
    public async Task Series_CountsOneValuePerBucket()
    {
        var site = await PropertyTraffic.FillAsync(database);
        var scope = site.Scope(EventBuilder.Start, EventBuilder.Start.AddHours(4));

        Assert.Equal("2 0 1 0", await CountsAsync(site, scope, new("colour", PropertyKind.Text), null));
        Assert.Equal("2 0 0 0", await CountsAsync(site, scope, new("colour", PropertyKind.Text), "red"));
        Assert.Equal("2 0 0 0", await CountsAsync(site, scope, new("tags", PropertyKind.List), "sale"));
        Assert.Equal("1 0 0 0", await CountsAsync(site, scope, new("tags", PropertyKind.List), "new"));
    }

    [Fact]
    public async Task Filters_KeepTheEventsOfMatchingVisits()
    {
        var site = await PropertyTraffic.FillAsync(database);
        var scope = site.Scope(FilterSet.Of(new ReportFilter(FilterField.EntryPage, FilterOperator.Is, ["/shop"])));

        var totals = await site.QueryAsync(session => PropertyTotalsQuery.RunAsync(session, scope, _buy, Token));

        Assert.Equal(2, totals.Holders);
    }

    [Fact]
    public async Task Table_ShowsNewestFirstInPages()
    {
        var site = await PropertyTraffic.FillAsync(database);

        var first = await site.QueryAsync(session => PropertyTableQuery.RunAsync(session, site.Scope(), PropertySubject.Events(null), new(1, 3), Token));
        var second = await site.QueryAsync(session => PropertyTableQuery.RunAsync(session, site.Scope(), PropertySubject.Events(null), new(2, 3), Token));

        Assert.Equal(4, first.Total);
        Assert.Equal(["subscribe", "buy", "buy"], first.Rows.Select(static row => row.EventName));
        Assert.Equal(EventBuilder.Start.AddMinutes(1), Assert.Single(second.Rows).At);
        Assert.Equal(20.5m, first.Rows[2].Properties.Single(static property => property.Key == "price").Number);
        Assert.Equal("[\"sale\"]", first.Rows[2].Properties.Single(static property => property.Key == "tags").Text);
    }

    [Fact]
    public async Task Table_HasOneRowPerVisitor()
    {
        var site = await PropertyTraffic.FillAsync(database);

        var table = await site.QueryAsync(session => PropertyTableQuery.RunAsync(session, site.Scope(), PropertySubject.Sessions, new(1, 10), Token));

        Assert.Equal(2, table.Total);
        Assert.Equal([EventBuilder.Start.AddMinutes(130), EventBuilder.Start], table.Rows.Select(static row => row.At));
        Assert.All(table.Rows, static row => Assert.Equal(row.Id, row.SessionId));
        Assert.Equal(["plan", "seats"], table.Rows[1].Properties.Select(static property => property.Key));
    }

    [Fact]
    public async Task OtherWorkspaces_AreNeverRead()
    {
        var site = await PropertyTraffic.FillAsync(database);
        var stranger = await TestSite.CreateAsync(database);
        var scope = site.Scope();

        foreach (var subject in new[] { PropertySubject.Events(null), PropertySubject.Sessions })
        {
            Assert.Empty(await stranger.QueryAsync(session => PropertyNamesQuery.RunAsync(session, scope, subject, Token)));
            Assert.Equal(new(0, 0, 0), await stranger.QueryAsync(session => PropertyTotalsQuery.RunAsync(session, scope, subject, Token)));
            Assert.Equal(0, (await stranger.QueryAsync(session => PropertyTableQuery.RunAsync(session, scope, subject, new PageRequest(1, 10), Token))).Total);
            Assert.Empty((await stranger.QueryAsync(session =>
                PropertyBreakdownQuery.RunAsync(session, scope, subject, new("plan", PropertyKind.Text), 10, Token))).Rows);
            Assert.Empty(await stranger.QueryAsync(session => PropertyValueQuery.RunAsync(session, scope, subject, new("plan", PropertyKind.Text), "", 10, Token)));
            Assert.Equal(0, (await stranger.QueryAsync(session => NumberQuery.TotalsAsync(session, scope, subject, "price", Token))).Count);
            Assert.Equal(0, (await stranger.QueryAsync(session => DateQuery.RunAsync(session, scope, subject, "due", Token))).Count);
        }
    }

    private static async Task<string> CountsAsync(TestSite site, ReportScope scope, PropertyKey key, string? value) =>
        string.Join(' ', (await site.QueryAsync(session => PropertySeriesQuery.RunAsync(session, scope, _buy, key, value, BucketUnit.Hour, Token))).Select(static point => point.Count));
}
