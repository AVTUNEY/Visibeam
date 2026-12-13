using Microsoft.EntityFrameworkCore;
using Npgsql;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Events;
using Visibeam.Storage.Sites;
using Visibeam.Storage.Tenancy;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Tenancy;

[Collection("Recording usage")]
public sealed class IsolationTests(TestDatabase database)
{
    private const string RowLevelSecurityViolation = "42501";

    private static readonly string[] _tablesOutsideWorkspaces = ["installation", "schema_migrations", "plans", "collector_reports"];

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public static TheoryData<string> EventTables() =>
        ["sites", "sessions", "visits", "events", "event_properties", "revenue", "session_properties", "event_receipts", "vitals", "error_issues", "error_occurrences",
            "site_recorders", "recordings", "recording_chunks", "recording_usage", "page_interactions", "page_snapshots"];

    [Fact]
    public async Task EveryTable_ForcesRowSecurity_OrIsListedAsOutsideWorkspaces()
    {
        var names = string.Join(',', _tablesOutsideWorkspaces.Select(static name => $"'{name}'"));
        var unprotected = await database.ScalarAsync<string>(
            $"""
            select coalesce(string_agg(relname, ', '), '') from pg_class
            where relnamespace = 'public'::regnamespace and relkind in ('r', 'p') and not relispartition
                and not (relrowsecurity and relforcerowsecurity) and relname not in ({names})
            """);

        Assert.Equal("", unprotected);
    }

    [Fact]
    public async Task Roles_CannotBypassRowSecurity_OrTouchPartitionsDirectly()
    {
        Assert.Equal(0L, await database.ScalarAsync<long>("select count(*) from pg_roles where rolname like 'visibeam%' and (rolbypassrls or rolsuper)"));
        Assert.Equal(0L, await database.ScalarAsync<long>(
            """
            select count(*) from pg_class cross join (values ('visibeam_web'), ('visibeam_collector')) as roles (name)
            where relispartition and relkind = 'r' and has_table_privilege(roles.name, pg_class.oid, 'select, insert, update, delete')
            """));
    }

    [Theory]
    [MemberData(nameof(EventTables))]
    public async Task Session_SeesOnlyItsOwnWorkspace(string table)
    {
        var mine = await FilledTenantAsync();
        var theirs = await FilledTenantAsync();
        await using var session = await database.Sessions.OpenAsync(mine.Access, Token);

        Assert.True(await CountAsync(session.Command($"select count(*) from {table}")) > 0);
        Assert.Equal(0, await CountAsync(session.Command($"select count(*) from {table} where workspace_id = '{theirs.Access.WorkspaceId}'")));
        await using var delete = session.Command($"delete from {table} where workspace_id = '{theirs.Access.WorkspaceId}'");
        Assert.Equal(0, await delete.ExecuteNonQueryAsync(Token));
    }

    [Fact]
    public async Task Session_CannotWriteIntoAnotherWorkspace()
    {
        var mine = await database.CreateTenantAsync();
        var theirs = await database.CreateTenantAsync();
        await using var session = await database.Sessions.OpenAsync(mine.Access, Token);
        await using var command = session.Command(
            $"insert into sites (id, workspace_id, name, domain, created_at) values ('{Guid.NewGuid()}', '{theirs.Access.WorkspaceId}', 'x', 'x.example', now())");

        var refusal = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync(Token));

        Assert.Equal(RowLevelSecurityViolation, refusal.SqlState);
    }

    [Fact]
    public async Task PooledConnection_CarriesNoWorkspaceOver()
    {
        var tenant = await database.CreateTenantAsync();
        await using var single = NpgsqlDataSource.Create(new NpgsqlConnectionStringBuilder(database.Options.WebConnection) { MaxPoolSize = 1 }.ConnectionString);
        await using (var connection = await single.OpenConnectionAsync(Token))
        {
            await using var transaction = await connection.BeginTransactionAsync(Token);
            await using var scoped = new NpgsqlCommand(
                $"select set_config('app.workspace_id', '{tenant.Access.WorkspaceId}', true); select count(*) from sites", connection, transaction);
            await scoped.ExecuteNonQueryAsync(Token);
            await transaction.CommitAsync(Token);
        }

        Assert.Equal(0, await CountAsync(single.CreateCommand("select count(*) from sites")));
    }

    [Fact]
    public async Task Session_SeesOnlyPeopleOfItsWorkspaceAndNoSignIns()
    {
        var mine = await database.CreateTenantAsync();
        var theirs = await database.CreateTenantAsync();
        foreach (var personId in new[] { mine.PersonId, theirs.PersonId })
        {
            await database.ExecuteAsync(
                $"insert into sign_in_sessions (id, person_id, token_hash, created_at, last_seen_at, expires_at) values ('{Guid.NewGuid()}', '{personId}', decode(md5('{personId}'), 'hex'), now(), now(), now())");
        }

        await using var session = await database.Sessions.OpenAsync(mine.Access, Token);

        Assert.Equal(mine.PersonId, Assert.Single(await session.Configuration.People.Select(static person => person.Id).ToListAsync(Token)));
        Assert.Equal(0, await CountAsync(session.Command("select count(*) from sign_in_sessions")));
        await using var change = session.Command("update people set display_name = 'x'");
        Assert.Equal(0, await change.ExecuteNonQueryAsync(Token));
    }

    [Fact]
    public async Task Access_EndsWithTheMembershipAndFollowsTheRole()
    {
        var tenant = await database.CreateTenantAsync();
        await database.ExecuteAsync($"update memberships set role = {(int)WorkspaceRole.Viewer} where person_id = '{tenant.PersonId}'");

        await Assert.ThrowsAsync<AccessChangedException>(() => database.Sites.ChangeAsync(tenant.Access, tenant.SiteId, "Mine", "mine.example", Token));
        Assert.NotNull(await database.Sites.FindAsync((await database.Workspaces.FindAsync(tenant.PersonId, tenant.Access.Slug, Token))!, tenant.SiteId, Token));

        await database.ExecuteAsync($"delete from memberships where person_id = '{tenant.PersonId}'");
        await Assert.ThrowsAsync<AccessChangedException>(() => database.Sites.ListAsync(tenant.Access, Token));
        Assert.Equal("Shop", await database.ScalarAsync<string>($"select name from sites where id = '{tenant.SiteId}'"));
    }

    [Fact]
    public async Task Viewer_CannotCreateSites()
    {
        var tenant = await database.CreateTenantAsync();
        await database.ExecuteAsync($"update memberships set role = {(int)WorkspaceRole.Viewer} where person_id = '{tenant.PersonId}'");
        var access = await database.Workspaces.FindAsync(tenant.PersonId, tenant.Access.Slug, Token);

        var creation = await database.Sites.CreateAsync(access!, "Another", "another.example", Token);

        Assert.Equal(SiteProblem.NotAllowed, creation.Problem);
        Assert.Equal(1L, await database.ScalarAsync<long>($"select count(*) from sites where workspace_id = '{tenant.Access.WorkspaceId}'"));
    }

    [Fact]
    public async Task Sites_OfAnotherWorkspaceAreNotFound()
    {
        var mine = await database.CreateTenantAsync();
        var theirs = await database.CreateTenantAsync();

        Assert.Null(await database.Sites.FindAsync(mine.Access, theirs.SiteId, Token));
        Assert.DoesNotContain(await database.Sites.ListAsync(mine.Access, Token), site => site.Id == theirs.SiteId);
        Assert.Null(await database.Workspaces.FindAsync(mine.PersonId, theirs.Access.Slug, Token));
    }

    [Theory]
    [InlineData("select email from people")]
    [InlineData("select name from sites")]
    [InlineData("select id from workspaces")]
    [InlineData("delete from events")]
    public async Task Collector_HasNoAccessBeyondIngestion(string sql)
    {
        await using var source = NpgsqlDataSource.Create(database.Options.CollectorConnection);
        await using var command = source.CreateCommand(sql);

        var refusal = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync(Token));

        Assert.Equal(RowLevelSecurityViolation, refusal.SqlState);
    }

    private static async Task<long> CountAsync(NpgsqlCommand command)
    {
        await using (command)
        {
            return (long)(await command.ExecuteScalarAsync(Token))!;
        }
    }

    private async Task<TestTenant> FilledTenantAsync()
    {
        var tenant = await database.CreateTenantAsync();
        var events = new EventBuilder(tenant);
        await new PostgresEventStore(database.Collector).WriteAsync(
            [
                events.Custom(0, "buy") with { Properties = [new("a", Domain.Events.PropertyKind.Text, "b")], Revenue = new(1, "EUR") },
                events.Identify(1, "ada", null, new Domain.Events.EventProperty("a", Domain.Events.PropertyKind.Text, "b")),
                events.Vitals(2, new(1, 1, 1, 1, 1)),
                events.Error(3, "broken"),
            ],
            Token);
        await new RecordingBuilder(database, tenant).FillAsync(events.View(4));
        return tenant;
    }
}
