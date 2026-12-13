using Visibeam.Analytics.Querying;
using Visibeam.Analytics.Recording;
using Visibeam.Analytics.Sessions;
using Visibeam.Domain.Reporting;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests.Recording;

public sealed class RecordingQueryTests(TestDatabase database)
{
    private static readonly Guid _ada = Guid.Parse("10000000-0000-0000-0000-000000000001");
    private static readonly Guid _bob = Guid.Parse("20000000-0000-0000-0000-000000000002");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task List_ShowsLengthPagesAndTheFirstPage()
    {
        var site = await FilledAsync();

        var list = await ListAsync(site, site.Scope(), RecordingSearch.All);

        Assert.Equal(2, list.Total);
        Assert.Equal([(_bob, 40L, 1L, "/pay"), (_ada, 90L, 2L, "/cups")], list.Rows.Select(static row => (row.SessionId, row.Seconds, row.Pages, row.FirstPath!)));
        Assert.Equal([2L, 4L], list.Rows.Select(static row => row.Moments));
        Assert.Equal("ada", list.Rows[1].Visitor.Identity);
    }

    [Fact]
    public async Task List_FollowsLengthSearchFiltersRangeAndPage()
    {
        var site = await FilledAsync();
        var pay = site.Scope(filters: new ReportFilter(FilterField.Path, FilterOperator.Is, ["/pay"]));
        var later = site.Scope(EventBuilder.Start.AddMinutes(10));

        Assert.Equal([_ada], await SessionsAsync(site, site.Scope(), new() { LeastSeconds = 41 }));
        Assert.Equal([_bob, _ada], await SessionsAsync(site, site.Scope(), new() { LeastSeconds = 40 }));
        Assert.Equal([_ada], await SessionsAsync(site, site.Scope(), Typed("ADA")));
        Assert.Equal([_ada], await SessionsAsync(site, site.Scope(), Typed("thanks")));
        Assert.Equal([_bob], await SessionsAsync(site, pay, RecordingSearch.All));
        Assert.Equal([_bob], await SessionsAsync(site, later, RecordingSearch.All));
        Assert.Equal([_ada], (await ListAsync(site, site.Scope(), RecordingSearch.All, new(2, 1))).Rows.Select(static row => row.SessionId));
        Assert.Empty(await SessionsAsync(site, site.Scope(), new() { IsSaved = true }));
        await database.ExecuteAsync($"update recordings set saved_at = now(), name = 'Broken cart' where site_id = '{site.Tenant.SiteId}' and session_id = '{_bob}'");
        Assert.Equal([_bob], await SessionsAsync(site, site.Scope(), new() { IsSaved = true }));
        Assert.Equal([_bob], await SessionsAsync(site, site.Scope(), Typed("broken")));
    }

    [Fact]
    public async Task Recording_HasItsMomentsAndItsContentInOrder()
    {
        var site = await FilledAsync();
        var visit = (await ListAsync(site, site.Scope(), RecordingSearch.All)).Rows[1].VisitId;

        var recording = await site.QueryAsync(session => RecordingQuery.RunAsync(session, site.Tenant.SiteId, visit, Token));
        var moments = await site.QueryAsync(session => VisitMomentsQuery.RunAsync(session, site.Tenant.SiteId, recording!, Token));
        var pieces = await site.QueryAsync(session => PiecesAsync(session, site.Tenant.SiteId, visit));
        var ofSession = await site.QueryAsync(session => SessionRecordingsQuery.RunAsync(session, site.Tenant.SiteId, _ada, 10, Token));

        Assert.Equal(
            [(VisitMomentKind.View, "/cups"), (VisitMomentKind.View, "/thanks"), (VisitMomentKind.Event, "buy"), (VisitMomentKind.Error, "TypeError: broken")],
            moments.Select(static moment => (moment.Kind, moment.Text)));
        Assert.Equal(2, pieces.Count);
        Assert.NotEqual(pieces[0].PageId, pieces[1].PageId);
        Assert.Equal([visit], ofSession.Select(static row => row.VisitId));
    }

    [Fact]
    public async Task Queries_SeeNothingOfAnotherWorkspace()
    {
        var mine = await TestSite.CreateAsync(database);
        var theirs = await FilledAsync();
        var siteId = theirs.Tenant.SiteId;
        var recording = (await ListAsync(theirs, theirs.Scope(), RecordingSearch.All)).Rows[0];

        Assert.Equal(0, (await ListAsync(mine, theirs.Scope(), RecordingSearch.All)).Total);
        Assert.Null((await mine.QueryAsync(async session => (Found: await RecordingQuery.RunAsync(session, siteId, recording.VisitId, Token), 0))).Found);
        Assert.Empty(await mine.QueryAsync(session => SessionRecordingsQuery.RunAsync(session, siteId, recording.SessionId, 10, Token)));
        Assert.Empty(await mine.QueryAsync(session => VisitMomentsQuery.RunAsync(session, siteId, recording, Token)));
        Assert.Empty(await mine.QueryAsync(session => PiecesAsync(session, siteId, recording.VisitId)));
    }

    private static RecordingSearch Typed(string text) => new() { Text = text, Visitor = new SessionSearch(text, [], []) };

    private static Task<RecordingList> ListAsync(TestSite site, ReportScope scope, RecordingSearch search, PageRequest? page = null) =>
        site.QueryAsync(session => RecordingListQuery.RunAsync(session, scope, search, page ?? new(1, 10), Token));

    private static async Task<IEnumerable<Guid>> SessionsAsync(TestSite site, ReportScope scope, RecordingSearch search) =>
        (await ListAsync(site, scope, search)).Rows.Select(static row => row.SessionId);

    private static async Task<IReadOnlyList<RecordingPiece>> PiecesAsync(Storage.Tenancy.TenantSession session, Guid siteId, Guid visitId)
    {
        var pieces = new List<RecordingPiece>();
        await RecordingContentQuery.RunAsync(
            session,
            siteId,
            visitId,
            piece =>
            {
                pieces.Add(piece);
                return Task.CompletedTask;
            },
            Token);
        return pieces;
    }

    private async Task<TestSite> FilledAsync()
    {
        var site = await TestSite.CreateAsync(database);
        var recordings = new RecordingBuilder(database, site.Tenant);
        var (cups, thanks, pay) = (site.Events.View(0, _ada, "/cups", "ada"), site.Events.View(1, _ada, "/thanks"), site.Events.View(20, _bob, "/pay"));
        await site.StoreAsync(cups, thanks, site.Events.Custom(1, "buy", _ada) with { OccurredAt = EventBuilder.Start.AddSeconds(70) }, pay);
        await site.StoreAsync(site.Events.Error(1, "broken", _ada) with { OccurredAt = EventBuilder.Start.AddSeconds(80) });
        await recordings.ReplayAsync(cups, 30);
        await recordings.ReplayAsync(thanks, 30);
        await recordings.ReplayAsync(pay, 45, from: 5);
        return site;
    }
}
