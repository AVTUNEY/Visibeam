using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Visibeam.Domain.Events;
using Visibeam.Domain.Workspaces;
using Visibeam.Ingestion.Events;
using Visibeam.Storage.Erasing;
using Visibeam.Storage.Events;
using Visibeam.Storage.Sites;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Erasing;

public sealed class DataTrimTests(TestDatabase database)
{
    private static readonly DateTimeOffset _today = new(2004, 6, 20, 9, 0, 0, TimeSpan.Zero);
    private static readonly ErasureLimits _small = new(3, 2);

    private readonly FakeTimeProvider _clock = new(_today);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private SiteKeepingService Keeping => new(database.Sessions, new(), _clock);

    [Fact]
    public async Task OldData_IsRemovedFromEveryTableAndYoungDataStays()
    {
        var (mine, theirs) = (await FilledAsync(), await FilledAsync());
        await Keeping.ChangeAsync(mine.Access, mine.SiteId, 30, Token);

        foreach (var (visit, day) in new[] { (Guid.NewGuid(), "2004-05-20"), (Guid.NewGuid(), "2004-05-22") })
        {
            await database.ExecuteAsync(
                $"insert into recordings (site_id, workspace_id, visit_id, session_id, started_at, ended_at, chunks, moments, bytes, saved_at) values ('{mine.SiteId}', '{mine.Access.WorkspaceId}', '{visit}', '{visit}', '{day}', '{day}', 1, 1, 1, '{day}')");
        }

        await TrimAsync();

        Assert.Equal(1L, await CountAsync(mine, "recordings"));
        Assert.Equal("2004-05-21", await BeginsAsync(mine));
        foreach (var table in new[] { "events", "event_properties", "revenue", "vitals", "error_occurrences" })
        {
            Assert.Equal(0L, await CountAsync(mine, $"{table} where occurred_at < '2004-05-21Z'"));
            Assert.True(await CountAsync(mine, table) > 0, table);
            Assert.True(await CountAsync(theirs, $"{table} where occurred_at < '2004-05-21Z'") > 0, table);
        }

        Assert.Equal(0L, await CountAsync(mine, "sessions where last_seen_at < '2004-05-21Z'"));
        Assert.Equal(0L, await CountAsync(mine, "visits where ended_at < '2004-05-21Z'"));
        Assert.Equal(0L, await CountAsync(mine, "session_properties where updated_at < '2004-05-21Z'"));
        Assert.Equal(1L, await CountAsync(mine, "sessions"));
        Assert.Equal("", await database.ScalarAsync<string>($"select coalesce(data_from::text, '') from sites where id = '{theirs.SiteId}'"));
    }

    [Fact]
    public async Task AMonth_IsDroppedOnlyWhenNobodyKeepsIt()
    {
        var (short1, long1) = (await database.CreateTenantAsync(), await database.CreateTenantAsync());
        foreach (var tenant in new[] { short1, long1 })
        {
            await StoreAsync(At(tenant, new(2001, 3, 5)), At(tenant, new(2001, 5, 5)));
            await Keeping.ChangeAsync(tenant.Access, tenant.SiteId, tenant == short1 ? 30 : 1_145, Token);
        }

        await TrimAsync();

        Assert.False(await ExistsAsync("events_2001_03"));
        Assert.False(await ExistsAsync("revenue_2001_03"));
        Assert.True(await ExistsAsync("events_2001_05"));
        Assert.Equal((0L, 1L), (await CountAsync(short1, "events"), await CountAsync(long1, "events")));
    }

    [Fact]
    public async Task ADroppedMonth_IsMadeAgainForALateEvent()
    {
        var tenant = await database.CreateTenantAsync();
        var store = new PostgresEventStore(database.Collector);
        await store.WriteAsync([At(tenant, new(2002, 2, 5))], Token);
        await Keeping.ChangeAsync(tenant.Access, tenant.SiteId, 30, Token);
        await TrimAsync();
        Assert.False(await ExistsAsync("events_2002_02"));

        await store.WriteAsync([At(tenant, new(2002, 2, 6))], Token);

        Assert.Equal(1L, await CountAsync(tenant, "events"));
        _clock.Advance(TimeSpan.FromDays(1));
        await TrimAsync();
        Assert.Equal(0L, await CountAsync(tenant, "events"));
        Assert.Equal(2L, await database.ScalarAsync<long>($"select sum(events)::bigint from event_usage where workspace_id = '{tenant.Access.WorkspaceId}'"));
    }

    [Fact]
    public async Task TheShorterOfPlanAndSite_Counts()
    {
        var tenant = await FilledAsync();
        await database.GiveAsync(tenant, new() { KeptDays = 60 });
        await Keeping.ChangeAsync(tenant.Access, tenant.SiteId, 90, Token);
        Assert.Equal(new(90, 60), await Keeping.ReadAsync(tenant.Access, tenant.SiteId, Token));

        await TrimAsync();
        Assert.Equal("2004-04-21", await BeginsAsync(tenant));

        await Keeping.ChangeAsync(tenant.Access, tenant.SiteId, 40, Token);
        await TrimAsync();
        Assert.Equal("2004-05-11", await BeginsAsync(tenant));
    }

    [Fact]
    public async Task ANewPlan_RemovesNothingInItsFirstWeek()
    {
        var tenant = await FilledAsync();
        await database.GiveAsync(tenant, new() { KeptDays = 30 });
        await database.ExecuteAsync($"update workspace_billing set plan_since = '2004-06-20 08:00Z' where workspace_id = '{tenant.Access.WorkspaceId}'");
        var before = await CountAsync(tenant, "events");

        await TrimAsync();
        Assert.Equal(before, await CountAsync(tenant, "events"));

        _clock.Advance(TimeSpan.FromDays(7));
        await TrimAsync();
        Assert.True(await CountAsync(tenant, "events") < before);
    }

    [Fact]
    public async Task Keeping_NeedsTheRoleAndTheWorkspace()
    {
        var (mine, theirs) = (await database.CreateTenantAsync(), await database.CreateTenantAsync());
        var viewer = await database.JoinAsync(mine, WorkspaceRole.Viewer);

        Assert.Equal(SiteProblem.NotAllowed, await Keeping.ChangeAsync(viewer, mine.SiteId, 30, Token));
        Assert.Equal(SiteProblem.NotAllowed, await Keeping.ChangeAsync(mine.Access, mine.SiteId, 29, Token));
        Assert.Equal(SiteProblem.NotFound, await Keeping.ChangeAsync(mine.Access, theirs.SiteId, 30, Token));
        Assert.Null(await Keeping.ReadAsync(mine.Access, theirs.SiteId, Token));
        Assert.Equal(0L, await database.ScalarAsync<long>($"select count(*) from sites where kept_days is not null and id in ('{mine.SiteId}', '{theirs.SiteId}')"));
    }

    private async Task<TestTenant> FilledAsync()
    {
        var tenant = await database.CreateTenantAsync();
        await database.ExecuteAsync($"update sites set created_at = '2003-01-01' where id = '{tenant.SiteId}'");
        foreach (var day in new DateOnly[] { new(2004, 3, 1), new(2004, 4, 15), new(2004, 5, 10), new(2004, 6, 15) })
        {
            var visitor = Guid.NewGuid();
            await StoreAsync(
                At(tenant, day, visitor),
                At(tenant, day, visitor) with { Kind = EventKind.Identify, Revenue = null, DistinctId = $"person-{day}", Properties = [new("plan", PropertyKind.Text, "pro")] },
                At(tenant, day, visitor) with { Kind = EventKind.Vitals, Revenue = null, Properties = [], Vitals = new(1, 1, 1, 1, 1) },
                At(tenant, day, visitor) with { Kind = EventKind.Error, Revenue = null, Properties = [], Error = new() { IssueId = Guid.NewGuid(), Name = "E", Message = $"{day}" } });
        }

        return tenant;
    }

    private static CollectedEvent At(TestTenant tenant, DateOnly day, Guid? visitor = null) =>
        new EventBuilder(tenant).Custom(0, "buy", visitor ?? Guid.NewGuid()) with
        {
            OccurredAt = new(day.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero),
            Properties = [new("size", PropertyKind.Text, "L")],
            Revenue = new(5, "EUR"),
        };

    private Task StoreAsync(params CollectedEvent[] events) => new PostgresEventStore(database.Collector).WriteAsync(events, Token);

    private Task TrimAsync() => new DataTrim(
        database.Web,
        new SiteErasure(database.Web, database.Sessions, TimeProvider.System, NullLogger<SiteErasure>.Instance),
        _clock,
        NullLogger<DataTrim>.Instance).RunAsync(_small, Token);

    private Task<string> BeginsAsync(TestTenant tenant) => database.ScalarAsync<string>($"select (data_from at time zone 'UTC')::date::text from sites where id = '{tenant.SiteId}'");

    private Task<bool> ExistsAsync(string table) => database.ScalarAsync<bool>($"select to_regclass('{table}') is not null");

    private Task<long> CountAsync(TestTenant tenant, string from) => database.ScalarAsync<long>(
        $"select count(*) from {from} {(from.Contains("where", StringComparison.Ordinal) ? "and" : "where")} site_id = '{tenant.SiteId}'");
}
