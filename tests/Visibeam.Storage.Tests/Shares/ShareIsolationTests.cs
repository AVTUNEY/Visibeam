using Npgsql;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Domain.Sites;
using Visibeam.Storage.Annotations;
using Visibeam.Storage.Events;
using Visibeam.Storage.Sites;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Shares;

public sealed class ShareIsolationTests(TestDatabase database)
{
    private const string NotPermitted = "42501";
    private const string ReadableTables = "annotations, boards, event_properties, events, revenue, saved_reports, sites, visits, vitals";

    private readonly TestShares _shares = new(database);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Role_MayReadTheListedTablesAndNothingElse()
    {
        var readable = await GrantedAsync("has_table_privilege('visibeam_share', pg_class.oid, 'select')");
        var partly = await GrantedAsync("has_any_column_privilege('visibeam_share', pg_class.oid, 'select') and not has_table_privilege('visibeam_share', pg_class.oid, 'select')");
        var writable = await GrantedAsync("has_table_privilege('visibeam_share', pg_class.oid, 'insert, update, delete, truncate') or has_any_column_privilege('visibeam_share', pg_class.oid, 'insert, update')");

        Assert.Equal((ReadableTables, "sessions", ""), (readable, partly, writable));
        Assert.False(await database.ScalarAsync<bool>("select has_column_privilege('visibeam_share', 'sessions', 'distinct_id', 'select')"));
        Assert.Equal(0L, await database.ScalarAsync<long>("select count(*) from pg_roles where rolname = 'visibeam_share' and (rolcanlogin or rolsuper or rolbypassrls)"));
    }

    [Fact]
    public async Task Session_ReadsOnlyTheSharedSite()
    {
        var tenant = await FilledAsync(database, "mine");
        var other = new TestTenant(tenant.Access, tenant.PersonId, await AddSiteAsync(tenant, "Other site"));
        await FillAsync(database, other, "other");
        await FilledAsync(database, "foreign");
        var access = await _shares.OpenAsync(tenant, TestShares.Everything with { Properties = ["open"] });

        await using var session = await database.Sessions.OpenAsync(access, Token);

        foreach (var table in new[] { "sessions", "visits", "events", "event_properties", "revenue", "vitals" })
        {
            await using var command = session.Command($"select string_agg(distinct site_id::text, ',') from {table}");
            Assert.Equal(tenant.SiteId.ToString(), await command.ExecuteScalarAsync(Token));
        }

        Assert.Equal("Shop", await TextAsync(session.Command("select string_agg(name, ',') from sites")));
        Assert.Equal("open", await TextAsync(session.Command("select string_agg(distinct key, ',') from event_properties")));
    }

    [Theory]
    [InlineData("select count(*) from people")]
    [InlineData("select count(*) from memberships")]
    [InlineData("select count(*) from workspaces")]
    [InlineData("select count(*) from shares")]
    [InlineData("select count(*) from audiences")]
    [InlineData("select count(*) from session_properties")]
    [InlineData("select count(*) from error_occurrences")]
    [InlineData("select count(*) from error_issues")]
    [InlineData("select distinct_id from sessions")]
    [InlineData("select * from find_share('x')")]
    [InlineData("update sites set name = 'x'")]
    [InlineData("delete from events")]
    [InlineData("insert into annotations (id) values (gen_random_uuid())")]
    public async Task Session_IsRefusedEverythingElse(string sql)
    {
        await using var session = await database.Sessions.OpenAsync(await _shares.OpenAsync(await database.CreateTenantAsync()), Token);
        await using var command = session.Command(sql);

        var refusal = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync(Token));

        Assert.Equal(NotPermitted, refusal.SqlState);
    }

    [Fact]
    public async Task Notes_AreReadOnlyWhenReleasedAndNeverWritten()
    {
        var tenant = await database.CreateTenantAsync();
        var notes = new AnnotationService(database.Sessions, TimeProvider.System);
        var range = new DateRange(EventBuilder.Start.AddDays(-1), EventBuilder.Start.AddDays(1));
        var draft = new AnnotationDraft(DateOnly.FromDateTime(EventBuilder.Start.Date), null, "Campaign");
        await notes.SaveAsync(tenant.Access, tenant.SiteId, null, tenant.PersonId, draft, TimeZoneInfo.Utc, Token);
        var released = await _shares.OpenAsync(tenant);
        var kept = await _shares.OpenAsync(tenant, TestShares.Everything with { ShowsNotes = false });

        Assert.Equal("Campaign", Assert.Single(await notes.ListAsync(released, tenant.SiteId, range, TimeZoneInfo.Utc, Token)).Note);
        Assert.Empty(await notes.ListAsync(kept, tenant.SiteId, range, TimeZoneInfo.Utc, Token));
        Assert.Equal(AnnotationProblem.NotAllowed, await notes.SaveAsync(released, tenant.SiteId, null, null, draft, TimeZoneInfo.Utc, Token));
    }

    [Fact]
    public async Task PooledConnection_LeavesTheRoleOfTheShareBehind()
    {
        var tenant = await database.CreateTenantAsync();
        var access = await _shares.OpenAsync(tenant);
        for (var round = 0; round < 20; round++)
        {
            await using (await database.Sessions.OpenAsync(access, Token))
            {
            }

            await using var session = await database.Sessions.OpenAsync(tenant.Access, Token);
            Assert.Equal("visibeam_web", await TextAsync(session.Command("select current_user::text")));
        }
    }

    internal static async Task<TestTenant> FilledAsync(TestDatabase database, string mark)
    {
        var tenant = await database.CreateTenantAsync();
        await FillAsync(database, tenant, mark);
        return tenant;
    }

    private static async Task FillAsync(TestDatabase database, TestTenant tenant, string mark)
    {
        var events = new EventBuilder(tenant);
        await new PostgresEventStore(database.Collector).WriteAsync(
            [
                events.View(0, path: $"/{mark}"),
                events.Custom(1, mark) with { Properties = [new("open", PropertyKind.Text, mark), new("closed", PropertyKind.Text, mark)], Revenue = new(5, "EUR") },
                events.Vitals(2, new(1, 1, 1, 1, 1)),
                events.Identify(3, $"person-{mark}", null, new EventProperty("email", PropertyKind.Text, mark)),
            ],
            Token);
    }

    private async Task<Guid> AddSiteAsync(TestTenant tenant, string name) =>
        (await new TrackedAddressService(database.Sessions, TimeProvider.System).CreateAsync(tenant.Access, new(SiteKind.Link, name, null, "shop.example"), Token)).Site!.Id;

    private Task<string> GrantedAsync(string condition) => database.ScalarAsync<string>(
        $"""
        select coalesce(string_agg(relname, ', ' order by relname), '') from pg_class
        where relnamespace = 'public'::regnamespace and relkind in ('r', 'p', 'v', 'm') and ({condition})
        """);

    private static async Task<string> TextAsync(NpgsqlCommand command)
    {
        await using (command)
        {
            return (string)(await command.ExecuteScalarAsync(Token))!;
        }
    }
}
