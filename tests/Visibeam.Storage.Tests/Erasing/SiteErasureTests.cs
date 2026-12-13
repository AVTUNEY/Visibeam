using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Visibeam.Domain.Events;
using Visibeam.Domain.Sites;
using Visibeam.Ingestion.Events;
using Visibeam.Storage.Erasing;
using Visibeam.Storage.Events;
using Visibeam.Storage.Sites;
using Visibeam.Storage.Tenancy;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Erasing;

[Collection(ErasureRuns.Name)]
public sealed class SiteErasureTests(TestDatabase database)
{
    private static readonly string[] _tables = ["events", "event_properties", "revenue", "visits", "sessions", "session_properties", "event_receipts", "vitals", "error_issues", "error_occurrences",
        "recordings", "recording_chunks", "page_interactions", "page_snapshots"];
    private static readonly ErasureLimits _small = new(3, 2, 2);

    private readonly FakeTimeProvider _clock = new(EventBuilder.Start) { AutoAdvanceAmount = TimeSpan.Zero };

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reset_RemovesEverythingOfTheSiteAndNothingOfOthers()
    {
        var mine = await FilledTenantAsync();
        var theirs = await FilledTenantAsync();
        var before = await CountAsync(theirs);

        Assert.Equal(SiteProblem.None, await At(60).ResetAsync(mine.Access, mine.SiteId, "Shop", Token));
        await EraseAsync();

        Assert.All(await CountAsync(mine), static row => Assert.Equal(0, row.Value));
        Assert.Equal(before, await CountAsync(theirs));
        Assert.All(before, static row => Assert.True(row.Value > 3));
        var site = await database.Sites.FindAsync(mine.Access, mine.SiteId, Token);
        Assert.Null(site!.ResetRequestedAt);
        Assert.Equal(EventBuilder.Start.AddMinutes(60), site.DataFrom);
    }

    [Fact]
    public async Task Reset_KeepsWhatHappenedAfterItBeganAndCountsTheOpenVisitAgain()
    {
        var tenant = await database.CreateTenantAsync();
        var events = new EventBuilder(tenant);
        var visitor = Guid.CreateVersion7();
        await StoreAsync(events.View(0, visitor), events.Custom(5, "buy", visitor), events.Identify(6, "ada", visitor, new EventProperty("plan", PropertyKind.Text, "pro")));
        await At(10).ResetAsync(tenant.Access, tenant.SiteId, "Shop", Token);
        await StoreAsync(events.View(12, visitor), events.View(20, visitor), events.Custom(25, "buy", visitor), events.View(30, Guid.CreateVersion7()));

        await EraseAsync();

        Assert.Equal(4, await ScalarAsync(tenant, "select count(*) from events"));
        Assert.Equal(2, await ScalarAsync(tenant, "select count(*) from sessions"));
        Assert.Equal(0, await ScalarAsync(tenant, "select count(*) from session_properties"));
        Assert.Equal(1, await ScalarAsync(tenant, "select count(*) from visits where views = 2 and custom_events = 1 and started_at = '2026-03-10 10:12Z' and ended_at = '2026-03-10 10:25Z'"));
        Assert.Equal(1, await ScalarAsync(tenant, "select count(*) from sessions where first_seen_at = '2026-03-10 10:12Z' and distinct_id = 'ada'"));
    }

    [Fact]
    public async Task Deletion_HidesTheSiteAtOnceAndLeavesNothing()
    {
        var tenant = await FilledTenantAsync();
        var events = new EventBuilder(tenant);
        await database.ExecuteAsync($"insert into audiences (id, workspace_id, site_id, kind, name, definition, created_at, updated_at) values (gen_random_uuid(), '{tenant.Access.WorkspaceId}', '{tenant.SiteId}', 1, 'x', '{{}}', now(), now())");

        Assert.Equal(SiteProblem.None, await At(300).DeleteAsync(tenant.Access, tenant.SiteId, " Shop ", Token));
        await StoreAsync(events.View(301), events.View(0));

        Assert.Empty(await database.Sites.ListAsync(tenant.Access, Token));
        Assert.DoesNotContain(await new PostgresSiteSource(database.Collector, TimeProvider.System).LoadAsync(Token), site => site.Id == tenant.SiteId);
        await EraseAsync();
        Assert.All(await CountAsync(tenant), static row => Assert.Equal(0, row.Value));
        Assert.Equal(1, await ScalarAsync(tenant, "select count(*) from sites", "id"));
        _clock.Advance(TimeSpan.FromMinutes(1));
        await EraseAsync();
        Assert.Equal(0, await ScalarAsync(tenant, "select count(*) from sites", "id"));
        Assert.Equal(0, await ScalarAsync(tenant, "select count(*) from audiences"));
        await StoreAsync(events.View(302));
        Assert.All(await CountAsync(tenant), static row => Assert.Equal(0, row.Value));
    }

    [Fact]
    public async Task Links_AreResetAndDeletedLikeSitesAndGiveTheirSlugBack()
    {
        var tenant = await database.CreateTenantAsync();
        var addresses = new TrackedAddressService(database.Sessions, _clock);
        var draft = new TrackedAddressDraft(SiteKind.Link, "Spring", $"spring-{tenant.SiteId:N}", "https://shop.example/");
        var link = tenant with { SiteId = (await addresses.CreateAsync(tenant.Access, draft, Token)).Site!.Id };
        await StoreAsync(new EventBuilder(link).View(0), new EventBuilder(tenant).View(0));
        await ReceiveEarlierAsync(link);

        Assert.Equal(SiteProblem.None, await At(10).ResetAsync(link.Access, link.SiteId, "Spring", Token));
        await EraseAsync();
        Assert.All(await CountAsync(link), static row => Assert.Equal(0, row.Value));
        Assert.Equal(1, await ScalarAsync(tenant, "select count(*) from events"));
        Assert.Equal(TrackedAddressProblem.SlugTaken, (await addresses.CreateAsync(tenant.Access, draft, Token)).Problem);

        Assert.Equal(SiteProblem.None, await At(20).DeleteAsync(link.Access, link.SiteId, "Spring", Token));
        Assert.Empty(await addresses.ListAsync(tenant.Access, SiteKind.Link, Token));
        _clock.Advance(TimeSpan.FromMinutes(1));
        await EraseAsync();
        Assert.Equal(TrackedAddressProblem.None, (await addresses.CreateAsync(tenant.Access, draft, Token)).Problem);
    }

    [Fact]
    public async Task Reset_RunsOnceWhenTwoHostsWorkOnIt()
    {
        var tenant = await FilledTenantAsync();
        await At(60).ResetAsync(tenant.Access, tenant.SiteId, "Shop", Token);

        await Task.WhenAll(EraseAsync(), EraseAsync());

        Assert.All(await CountAsync(tenant), static row => Assert.Equal(0, row.Value));
    }

    [Fact]
    public async Task Failure_OfOneSiteDoesNotHoldBackTheNext()
    {
        var (first, second) = (await FilledTenantAsync(), await FilledTenantAsync());
        await database.ExecuteAsync(
            $"""
            create function refuse_erasing() returns trigger language plpgsql as 'begin raise exception ''refused''; end';
            create trigger refuse_erasing before delete on sessions for each row when (old.site_id = '{first.SiteId}') execute function refuse_erasing();
            """);
        await At(60).ResetAsync(first.Access, first.SiteId, "Shop", Token);
        await At(61).ResetAsync(second.Access, second.SiteId, "Shop", Token);

        await EraseAsync();
        Assert.All(await CountAsync(second), static row => Assert.Equal(0, row.Value));
        Assert.Contains(await CountAsync(first), static row => row.Value > 0);

        await database.ExecuteAsync("drop trigger refuse_erasing on sessions; drop function refuse_erasing()");
        await EraseAsync();
        Assert.All(await CountAsync(first), static row => Assert.Equal(0, row.Value));
    }

    [Fact]
    public async Task Requests_NeedTheNameTheRoleAndTheWorkspace()
    {
        var mine = await database.CreateTenantAsync();
        var theirs = await database.CreateTenantAsync();
        var viewer = new WorkspaceAccess(mine.Access.WorkspaceId, "", "", Domain.Workspaces.WorkspaceRole.Viewer);
        var sites = At(0);

        foreach (var request in new Func<WorkspaceAccess, Guid, string, CancellationToken, Task<SiteProblem>>[] { sites.ResetAsync, sites.DeleteAsync })
        {
            Assert.Equal(SiteProblem.NameDoesNotMatch, await request(mine.Access, mine.SiteId, "shop", Token));
            Assert.Equal(SiteProblem.NotAllowed, await request(viewer, mine.SiteId, "Shop", Token));
            Assert.Equal(SiteProblem.NotFound, await request(mine.Access, theirs.SiteId, "Shop", Token));
        }

        Assert.Equal(SiteProblem.NotAllowed, await sites.ChangeAsync(viewer, mine.SiteId, "New", "new.example", Token));
        Assert.Equal(SiteProblem.NotFound, await sites.ChangeAsync(mine.Access, theirs.SiteId, "New", "new.example", Token));
        Assert.Equal(SiteProblem.NameRequired, await sites.ChangeAsync(mine.Access, mine.SiteId, " ", "new.example", Token));
        Assert.Equal(SiteProblem.InvalidDomain, await sites.ChangeAsync(mine.Access, mine.SiteId, "New", "nowhere", Token));
        Assert.Equal(SiteProblem.None, await sites.ChangeAsync(mine.Access, mine.SiteId, " New ", "https://New.example/a", Token));
        var changed = await sites.FindAsync(mine.Access, mine.SiteId, Token);
        Assert.Equal(("New", "new.example"), (changed!.Name, changed.Domain));
        Assert.Equal("Shop", (await sites.FindAsync(theirs.Access, theirs.SiteId, Token))!.Name);
    }

    private SiteService At(int minute)
    {
        var moment = EventBuilder.Start.AddMinutes(minute);
        if (moment > _clock.GetUtcNow())
        {
            _clock.SetUtcNow(moment);
        }

        return new(database.Sessions, new(), _clock);
    }

    private Task EraseAsync() => new SiteErasure(database.Web, database.Sessions, _clock, NullLogger<SiteErasure>.Instance).RunAsync(_small, Token);

    private Task StoreAsync(params CollectedEvent[] events) => new PostgresEventStore(database.Collector).WriteAsync(events, Token);

    private async Task<TestTenant> FilledTenantAsync()
    {
        var tenant = await database.CreateTenantAsync();
        var events = new EventBuilder(tenant);
        for (var visitor = 0; visitor < 5; visitor++)
        {
            var session = Guid.CreateVersion7();
            await StoreAsync(
                events.View(visitor, session),
                events.Custom(visitor + 1, "buy", session) with { Properties = [new("a", PropertyKind.Text, "b")], Revenue = new(1, "EUR") },
                events.Vitals(visitor + 1, new(2500, null, 0.1, null, 90), session),
                events.Error(visitor + 2, $"failure {visitor}", session),
                events.Identify(visitor + 2, $"person-{visitor}", session, new EventProperty("plan", PropertyKind.Text, "pro")));
            await new RecordingBuilder(database, tenant).FillAsync(events.View(visitor, session, $"/{visitor}"));
        }

        await ReceiveEarlierAsync(tenant);
        return tenant;
    }

    private Task ReceiveEarlierAsync(TestTenant tenant) =>
        database.ExecuteAsync($"update event_receipts set received_at = '2026-03-10 10:05Z' where site_id = '{tenant.SiteId}'");

    private async Task<Dictionary<string, long>> CountAsync(TestTenant tenant)
    {
        var counts = new Dictionary<string, long>();
        foreach (var table in _tables)
        {
            counts[table] = await ScalarAsync(tenant, $"select count(*) from {table}");
        }

        return counts;
    }

    private Task<long> ScalarAsync(TestTenant tenant, string sql, string column = "site_id") =>
        database.ScalarAsync<long>($"{sql}{(sql.Contains(" where ", StringComparison.Ordinal) ? " and" : " where")} {column} = '{tenant.SiteId}'");
}
