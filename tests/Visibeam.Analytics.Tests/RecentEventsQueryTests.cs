using Visibeam.Analytics.Realtime;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests;

public sealed class RecentEventsQueryTests(TestDatabase database)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Feed_HasTheLatestEventsOfTheRange_NewestFirst()
    {
        var site = await TestSite.CreateAsync(database);
        var visitor = Guid.NewGuid();
        await site.StoreAsync(
            site.Events.View(-31, visitor, "/too-early"),
            site.Events.View(-20, visitor, "/a", "ada"),
            site.Events.View(-10, visitor, "/b"),
            site.Events.Custom(-5, "order", visitor),
            site.Events.View(5, visitor, "/from-the-future"));
        var scope = site.Scope(EventBuilder.Start.AddMinutes(-30), EventBuilder.Start);

        var all = await site.QueryAsync(session => RecentEventsQuery.RunAsync(session, scope, 10, Token));
        var latest = await site.QueryAsync(session => RecentEventsQuery.RunAsync(session, scope, 1, Token));

        Assert.Equal(["/", "/b", "/a"], all.Select(static item => item.Path));
        Assert.Equal(["order", null, null], all.Select(static item => item.Name));
        Assert.All(all, item => Assert.Equal((visitor, "ada", "GE"), (item.SessionId, item.Visitor.Identity, item.Visitor.Country)));
        Assert.Equal(all[0], Assert.Single(latest));
    }

    [Fact]
    public async Task AnotherWorkspace_SeesNoActivity()
    {
        var theirs = await TestSite.CreateAsync(database);
        var mine = await TestSite.CreateAsync(database);
        await theirs.StoreAsync(theirs.Events.View(0));

        Assert.Empty(await mine.QueryAsync(session => RecentEventsQuery.RunAsync(session, theirs.Scope(), 10, Token)));
    }
}
