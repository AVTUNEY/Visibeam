using System.Text.Json;
using Visibeam.Domain.Events;
using Visibeam.Domain.Workspaces;
using Visibeam.Ingestion.Events;
using Visibeam.Storage.Events;
using Visibeam.Storage.Visitors;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Visitors;

public sealed class VisitorDataTests(TestDatabase database)
{
    private const string Ada = "ada@example.test";

    private static readonly string[] _tables =
        ["sessions", "visits", "events", "event_properties", "revenue", "session_properties", "vitals", "error_occurrences",
         "recordings", "recording_chunks", "page_interactions", "page_snapshots"];

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private VisitorDataService Visitors => new(database.Sessions, TimeProvider.System);

    [Fact]
    public async Task Find_CountsEverySessionOfThePerson()
    {
        var tenant = await FilledAsync();

        var found = await Visitors.FindAsync(tenant.Access, tenant.SiteId, $" {Ada} ", Token);

        Assert.Equal(new(2, 2, 4, EventBuilder.Start, EventBuilder.Start.AddMinutes(64)), found);
        Assert.Equal(0, (await Visitors.FindAsync(tenant.Access, tenant.SiteId, "nobody", Token))!.Sessions);
    }

    [Fact]
    public async Task Export_HoldsEveryTableAndNobodyElse()
    {
        var tenant = await FilledAsync();
        using var file = new MemoryStream();

        Assert.Equal(VisitorProblem.None, await Visitors.ExportAsync(tenant.Access, tenant.SiteId, Ada, file, Token));

        using var json = JsonDocument.Parse(file.ToArray());
        Assert.Equal(Ada, json.RootElement.GetProperty("visitor").GetString());
        Assert.All(_tables, table => Assert.True(json.RootElement.GetProperty(table).GetArrayLength() > 0, table));
        Assert.Equal(4, json.RootElement.GetProperty("events").GetArrayLength());
        Assert.Equal("pro", json.RootElement.GetProperty("session_properties")[0].GetProperty("text_value").GetString());
        var text = json.RootElement.GetRawText();
        Assert.DoesNotContain("bob", text, StringComparison.Ordinal);
        Assert.DoesNotContain($"{tenant.Access.WorkspaceId}", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Erase_LeavesNothingOfThePersonAndEverythingOfOthers()
    {
        var (tenant, neighbour) = (await FilledAsync(), await FilledAsync());
        var before = await CountAsync(neighbour);

        var erasure = await Visitors.EraseAsync(tenant.Access, tenant.SiteId, Ada, Token);

        Assert.Equal((2, VisitorProblem.None), (erasure.Sessions, erasure.Problem));
        Assert.True(erasure.Rows > 8);
        Assert.Equal(before, await CountAsync(neighbour));
        foreach (var table in await database.ScalarAsync<string[]>(
            """
            select array_agg(name) from site_tables()
            where exists (select from pg_attribute where attrelid = name::regclass and attname = 'session_id' and not attisdropped)
            """))
        {
            Assert.Equal(0L, await database.ScalarAsync<long>(
                $"select count(*) from {table} where site_id = '{tenant.SiteId}' and session_id not in (select id from sessions where distinct_id = 'bob')"));
        }

        Assert.Equal(1L, await database.ScalarAsync<long>($"select count(*) from recording_chunks where site_id = '{tenant.SiteId}'"));
        Assert.Equal(1L, await database.ScalarAsync<long>($"select count(*) from sessions where site_id = '{tenant.SiteId}'"));
        Assert.Equal("only bob", await database.ScalarAsync<string>($"select string_agg(message, ',') from error_issues where site_id = '{tenant.SiteId}'"));
        Assert.Equal(VisitorProblem.NotFound, (await Visitors.EraseAsync(tenant.Access, tenant.SiteId, Ada, Token)).Problem);
    }

    [Fact]
    public async Task Log_TellsWhatHappenedButNotToWhom()
    {
        var tenant = await FilledAsync();
        await Visitors.ExportAsync(tenant.Access, tenant.SiteId, Ada, Stream.Null, Token);
        await Visitors.EraseAsync(tenant.Access, tenant.SiteId, Ada, Token);

        var log = await database.ScalarAsync<string>($"select string_agg(audit_entries::text, ' ') from audit_entries where workspace_id = '{tenant.Access.WorkspaceId}'");

        Assert.Equal(2L, await database.ScalarAsync<long>($"select count(*) from audit_entries where workspace_id = '{tenant.Access.WorkspaceId}' and action in (81, 82)"));
        Assert.DoesNotContain("ada", log, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Nobody_ReachesVisitorsOfAnotherWorkspaceOrWithoutTheRole()
    {
        var (mine, theirs) = (await FilledAsync(), await FilledAsync());
        var viewer = await database.JoinAsync(mine, WorkspaceRole.Viewer);

        Assert.Null(await Visitors.FindAsync(mine.Access, theirs.SiteId, Ada, Token));
        Assert.Equal(VisitorProblem.NotFound, await Visitors.ExportAsync(mine.Access, theirs.SiteId, Ada, Stream.Null, Token));
        Assert.Equal(VisitorProblem.NotFound, (await Visitors.EraseAsync(mine.Access, theirs.SiteId, Ada, Token)).Problem);
        Assert.Null(await Visitors.FindAsync(viewer, mine.SiteId, Ada, Token));
        Assert.Equal(VisitorProblem.NotAllowed, await Visitors.ExportAsync(viewer, mine.SiteId, Ada, Stream.Null, Token));
        Assert.Equal(VisitorProblem.NotAllowed, (await Visitors.EraseAsync(viewer, mine.SiteId, Ada, Token)).Problem);

        Assert.Equal(await CountAsync(mine), await CountAsync(theirs));
    }

    private async Task<TestTenant> FilledAsync()
    {
        var tenant = await database.CreateTenantAsync();
        var events = new EventBuilder(tenant);
        var (phone, laptop, bob) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        CollectedEvent[] stored =
        [
            events.View(0, phone, distinctId: Ada),
            events.Identify(1, Ada, phone, new EventProperty("plan", PropertyKind.Text, "pro")),
            events.Custom(2, "buy", phone) with { Properties = [new("size", PropertyKind.Text, "L")], Revenue = new(5, "EUR") },
            events.View(60, laptop, distinctId: Ada),
            events.Custom(61, "share", laptop),
            events.Vitals(62, new(1, 1, 1, 1, 1), laptop),
            events.Error(63, "only ada", laptop),
            events.Error(64, "both", laptop),
            events.View(0, bob, distinctId: "bob"),
            events.Error(1, "only bob", bob),
        ];
        await new PostgresEventStore(database.Collector).WriteAsync([.. stored.Select(item => item.Error?.Message == "both" ? item with { Error = null, Kind = EventKind.Vitals, Vitals = new(2, 2, 2, 2, 2) } : item)], Token);
        await RecordAsync(tenant, phone, "/ada");
        await RecordAsync(tenant, bob, "/bob");
        return tenant;
    }

    private async Task RecordAsync(TestTenant tenant, Guid session, string path)
    {
        var (owner, page) = ($"'{tenant.SiteId}', '{tenant.Access.WorkspaceId}'", Guid.NewGuid());
        var visit = await database.ScalarAsync<Guid>($"select id from visits where site_id = '{tenant.SiteId}' and session_id = '{session}'");
        foreach (var sql in new[]
        {
            $"insert into recordings (site_id, workspace_id, visit_id, session_id, started_at, ended_at, chunks, moments, bytes) values ({owner}, '{visit}', '{session}', now(), now(), 1, 1, 1)",
            $"insert into recording_chunks (site_id, workspace_id, visit_id, page_id, number, started_at, content) values ({owner}, '{visit}', '{page}', 0, now(), '\\x01')",
            $"insert into page_interactions (site_id, workspace_id, visit_id, session_id, page_id, number, occurred_at, kind, path, width_class, page_width, page_height) values ({owner}, '{visit}', '{session}', '{page}', 0, now(), 1, '{path}', 1, 1, 1)",
            $"insert into page_snapshots (site_id, workspace_id, session_id, path, width_class, taken_at, page_width, page_height, content) values ({owner}, '{session}', '{path}', 1, now(), 1, 1, '\\x01')",
        })
        {
            await database.ExecuteAsync(sql);
        }
    }

    private async Task<Dictionary<string, long>> CountAsync(TestTenant tenant)
    {
        var counts = new Dictionary<string, long>();
        foreach (var table in _tables)
        {
            counts[table] = await database.ScalarAsync<long>($"select count(*) from {table} where site_id = '{tenant.SiteId}'");
        }

        return counts;
    }
}
