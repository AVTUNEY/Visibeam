using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Visibeam.Domain.Events;
using Visibeam.Domain.Workspaces;
using Visibeam.Ingestion.Events;
using Visibeam.Storage.Erasing;
using Visibeam.Storage.Moving;
using Visibeam.Storage.Sites;
using Visibeam.Storage.Tenancy;
using Visibeam.Storage.Tests.Erasing;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Moving;

[Collection(ErasureRuns.Name)]
public sealed class SiteMoveTests(TestDatabase database)
{
    private static readonly string[] _tables = ["events", "event_properties", "revenue", "visits", "sessions", "session_properties", "event_receipts",
        "recordings", "recording_chunks", "page_interactions", "page_snapshots"];
    private static readonly MoveLimits _small = new(3, 2);

    private readonly FakeTimeProvider _clock = new(EventBuilder.Start) { AutoAdvanceAmount = TimeSpan.Zero };

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private SiteMove Move => new(database.Web, database.Sessions, database.Workspaces, new(), _clock, NullLogger<SiteMove>.Instance);

    [Fact]
    public async Task Move_TakesEveryRowAndEverythingSavedWithTheSite()
    {
        var (site, destination) = await FilledAsync();
        var neighbour = await FilledAsync();
        var before = await CountAsync(site, site.Tenant.Access);
        await SaveForSiteAsync(site);
        await AddMonitoringAsync(site);
        Assert.All(before, static row => Assert.True(row.Value > 3));
        Assert.Equal(MoveProblem.None, await Move.RequestAsync(site.Tenant.Access, site.Tenant.SiteId, destination.WorkspaceId, Token));
        Assert.Null(await database.Sites.FindAsync(site.Tenant.Access, site.Tenant.SiteId, Token));
        Assert.NotNull((await database.Sites.FindAsync(destination, site.Tenant.SiteId, Token))!.MovedFrom);
        foreach (var table in new[] { "audiences", "annotations", "saved_reports", "alert_rules", "report_schedules", "site_recorders" })
        {
            Assert.Equal(1L, await database.ScalarAsync<long>($"select count(*) from {table} where workspace_id = '{destination.WorkspaceId}' and site_id = '{site.Tenant.SiteId}'"));
        }

        await Move.RunAsync(_small, Token);

        Assert.Equal(before, await CountAsync(site, destination));
        Assert.All(await CountAsync(site, site.Tenant.Access), static row => Assert.Equal(0, row.Value));
        Assert.Equal(before, await CountAsync(neighbour.Site, neighbour.Site.Tenant.Access));
        foreach (var table in new[] { "vitals", "error_issues", "error_occurrences" })
        {
            Assert.Equal(7L, await database.ScalarAsync<long>($"select count(*) from {table} where workspace_id = '{destination.WorkspaceId}'"));
        }

        _clock.Advance(TimeSpan.FromMinutes(2));
        await Move.RunAsync(_small, Token);
        Assert.Null((await database.Sites.FindAsync(destination, site.Tenant.SiteId, Token))!.MovedFrom);
    }

    [Fact]
    public async Task AddressOfALink_GoesWithIt()
    {
        var (site, destination) = await FilledAsync();
        var addresses = new TrackedAddressService(database.Sessions, _clock);
        var link = new TrackedAddressDraft(Domain.Sites.SiteKind.Link, "Spring", $"moved-{site.Tenant.SiteId:N}", "https://shop.example/");
        var moving = (await addresses.CreateAsync(site.Tenant.Access, link, Token)).Site!;

        Assert.Equal(MoveProblem.None, await Move.RequestAsync(site.Tenant.Access, moving.Id, destination.WorkspaceId, Token));
        await database.ExecuteAsync($"delete from sites where id = '{moving.Id}'");

        Assert.Equal(TrackedAddressProblem.SlugTaken, (await addresses.CreateAsync(site.Tenant.Access, link, Token)).Problem);
        Assert.Equal(TrackedAddressProblem.None, (await addresses.CreateAsync(destination, link, Token)).Problem);
    }

    [Fact]
    public async Task EventsThatArriveMeanwhile_ReachTheNewWorkspaceOnce()
    {
        var (site, destination) = await FilledAsync();
        var visitor = Guid.CreateVersion7();
        CollectedEvent[] early = [site.Events.View(100, visitor), site.Events.Custom(101, "buy", visitor)];
        await site.StoreAsync(early);
        var events = await database.ScalarAsync<long>($"select count(*) from events where site_id = '{site.Tenant.SiteId}'");

        await Move.RequestAsync(site.Tenant.Access, site.Tenant.SiteId, destination.WorkspaceId, Token);
        await site.StoreAsync([.. early, site.Events.View(105, visitor)]);
        await Task.WhenAll(
            Move.RunAsync(_small, Token),
            site.StoreAsync(site.Events.View(106, visitor)),
            site.StoreAsync(site.Events.View(107), site.Events.Identify(108, "ada", visitor, new EventProperty("plan", PropertyKind.Text, "pro"))));
        await LateRowAsync(site);
        _clock.Advance(TimeSpan.FromMinutes(2));
        await Move.RunAsync(_small, Token);

        Assert.All(await CountAsync(site, site.Tenant.Access), static row => Assert.Equal(0, row.Value));
        Assert.Equal(events + 3, (await CountAsync(site, destination))["events"]);
        Assert.Equal(1L, await database.ScalarAsync<long>(
            $"select count(*) from visits where site_id = '{site.Tenant.SiteId}' and session_id = '{visitor}' and views = 3 and custom_events = 1"));
    }

    [Fact]
    public async Task ADeletionAfterTheMove_WaitsForItAndLeavesNothing()
    {
        var (site, destination) = await FilledAsync();
        await Move.RequestAsync(site.Tenant.Access, site.Tenant.SiteId, destination.WorkspaceId, Token);
        Assert.Equal(SiteProblem.None, await new SiteService(database.Sessions, new(), _clock).DeleteAsync(destination, site.Tenant.SiteId, "Shop", Token));
        await EraseAsync();
        Assert.Equal(1L, await database.ScalarAsync<long>($"select count(*) from sites where id = '{site.Tenant.SiteId}'"));

        for (var round = 0; round < 3; round++)
        {
            _clock.Advance(TimeSpan.FromMinutes(2));
            await Move.RunAsync(_small, Token);
            await EraseAsync();
        }

        foreach (var table in _tables)
        {
            Assert.Equal(0L, await database.ScalarAsync<long>($"select count(*) from {table} where site_id = '{site.Tenant.SiteId}'"));
        }
    }

    [Fact]
    public async Task Move_NeedsTheRightsOnBothSides()
    {
        var mine = await database.CreateTenantAsync();
        var theirs = await database.CreateTenantAsync();
        var member = await database.JoinAsync(mine, WorkspaceRole.Member);
        await database.JoinAsync(theirs, member.PersonId!.Value, WorkspaceRole.Owner);
        var viewer = await database.AddPersonAsync();
        var manager = await database.JoinAsync(mine, viewer, WorkspaceRole.Manager);
        await database.JoinAsync(theirs, viewer, WorkspaceRole.Viewer);

        Assert.Equal(MoveProblem.NotAllowed, await Move.RequestAsync(member, mine.SiteId, theirs.Access.WorkspaceId, Token));
        Assert.Equal(MoveProblem.NotAllowed, await Move.RequestAsync(manager, mine.SiteId, theirs.Access.WorkspaceId, Token));
        Assert.Equal(MoveProblem.NotAllowed, await Move.RequestAsync(mine.Access, mine.SiteId, theirs.Access.WorkspaceId, Token));
        Assert.Equal(MoveProblem.NotAllowed, await Move.RequestAsync(mine.Access, mine.SiteId, mine.Access.WorkspaceId, Token));
        Assert.Empty(await Move.DestinationsAsync(member, Token));
        await database.JoinAsync(theirs, mine.PersonId, WorkspaceRole.Member);
        Assert.Equal(MoveProblem.NotFound, await Move.RequestAsync(mine.Access, theirs.SiteId, theirs.Access.WorkspaceId, Token));
        Assert.NotNull(await database.Sites.FindAsync(mine.Access, mine.SiteId, Token));
        await new SiteService(database.Sessions, new(), _clock).ResetAsync(mine.Access, mine.SiteId, "Shop", Token);
        Assert.Equal(MoveProblem.Busy, await Move.RequestAsync(mine.Access, mine.SiteId, theirs.Access.WorkspaceId, Token));
    }

    [Fact]
    public async Task Pieces_AreMovedOnlyForSitesThatAreMoving()
    {
        var (site, destination) = await FilledAsync();
        await using var session = await database.Sessions.OpenAsync(destination, Token);
        await using var command = session.Command($"select move_site_piece('{site.Tenant.SiteId}', 'events', null, 100)");

        Assert.IsType<DBNull>(await command.ExecuteScalarAsync(Token));
        Assert.Equal(0L, (await CountAsync(site, destination))["events"]);
    }

    [Fact]
    public async Task EveryTableOfASite_CanBeMoved() =>
        Assert.Equal("", await database.ScalarAsync<string>(
            """
            select coalesce(string_agg(name, ', '), '') from site_tables()
            where not exists (select from pg_policies where tablename = name and policyname = 'site_moves')
            """));

    private async Task SaveForSiteAsync(TestSite site)
    {
        var owner = $"gen_random_uuid(), '{site.Tenant.Access.WorkspaceId}', '{site.Tenant.SiteId}'";
        await database.ExecuteAsync($"insert into audiences (id, workspace_id, site_id, kind, name, definition, created_at, updated_at) values ({owner}, 1, 'x', '{{}}', now(), now())");
        await database.ExecuteAsync($"insert into saved_reports (id, workspace_id, site_id, kind, name, definition, created_at, updated_at) values ({owner}, 1, 'x', '{{}}', now(), now())");
        await database.ExecuteAsync($"insert into annotations (id, workspace_id, site_id, occurred_at, is_all_day, note, created_at, updated_at) values ({owner}, now(), true, 'x', now(), now())");
        await database.ExecuteAsync(
            $"insert into alert_rules (id, workspace_id, site_id, metric, test, unit, time_zone, recipients, is_paused, next_from, due_at, created_at, updated_at) values ({owner}, 1, 3, 1, 'UTC', '{{}}', true, now(), now(), now(), now())");
        await database.ExecuteAsync(
            $"insert into report_schedules (id, workspace_id, site_id, rhythm, hour, time_zone, recipients, is_paused, due_at, created_at, updated_at) values ({owner}, 1, 8, 'UTC', '{{}}', true, now(), now(), now())");
    }

    private async Task AddMonitoringAsync(TestSite site)
    {
        var (workspace, id) = (site.Tenant.Access.WorkspaceId, site.Tenant.SiteId);
        await database.ExecuteAsync("select ensure_monitoring_partitions('2026-03-01')");
        await database.ExecuteAsync(
            $"insert into vitals (id, workspace_id, site_id, session_id, visit_id, occurred_at, path) select gen_random_uuid(), '{workspace}', '{id}', '{id}', '{id}', '2026-03-10'::timestamptz + n * interval '1 minute', '/' from generate_series(1, 7) as n");
        await database.ExecuteAsync(
            $"insert into error_issues (id, workspace_id, site_id, name, message, first_seen_at, last_seen_at) select gen_random_uuid(), '{workspace}', '{id}', 'x', 'x', now(), now() from generate_series(1, 7)");
        await database.ExecuteAsync(
            $"insert into error_occurrences (id, workspace_id, site_id, session_id, visit_id, occurred_at, issue_id, name, message, frames, tags, is_handled, path) select gen_random_uuid(), '{workspace}', '{id}', '{id}', '{id}', '2026-03-10', '{id}', 'x', 'x', '[]', '{{}}', false, '/' from generate_series(1, 7)");
    }

    private Task EraseAsync() => new SiteErasure(database.Web, database.Sessions, _clock, NullLogger<SiteErasure>.Instance).RunAsync(new(50, 50), Token);

    private Task LateRowAsync(TestSite site) => database.ExecuteAsync(
        $"update events set workspace_id = '{site.Tenant.Access.WorkspaceId}' where site_id = '{site.Tenant.SiteId}' and occurred_at = '2026-03-10 11:46Z'");

    private async Task<(TestSite Site, WorkspaceAccess Destination)> FilledAsync()
    {
        var site = await TestSite.CreateAsync(database);
        for (var visitor = 0; visitor < 5; visitor++)
        {
            var session = Guid.CreateVersion7();
            await site.StoreAsync(
                site.Events.View(visitor, session),
                site.Events.Custom(visitor + 1, "buy", session) with { Properties = [new("a", PropertyKind.Text, "b")], Revenue = new(1, "EUR") },
                site.Events.Identify(visitor + 2, $"person-{visitor}", session, new EventProperty("plan", PropertyKind.Text, "pro")));
            await new RecordingBuilder(database, site.Tenant).FillAsync(site.Events.View(visitor, session, $"/{visitor}"));
        }

        var other = await database.CreateTenantAsync("Destination");
        return (site, await database.JoinAsync(other, site.Tenant.PersonId, WorkspaceRole.Member));
    }

    private async Task<Dictionary<string, long>> CountAsync(TestSite site, WorkspaceAccess access)
    {
        var counts = new Dictionary<string, long>();
        foreach (var table in _tables)
        {
            counts[table] = await database.ScalarAsync<long>(
                $"select count(*) from {table} where site_id = '{site.Tenant.SiteId}' and workspace_id = '{access.WorkspaceId}'");
        }

        return counts;
    }
}
