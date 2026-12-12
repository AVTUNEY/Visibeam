using Visibeam.Domain.Events;
using Visibeam.Ingestion.Events;
using Visibeam.Storage.Events;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Events;

public sealed class PostgresEventStoreTests(TestDatabase database)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private readonly PostgresEventStore _store = new(database.Collector);

    [Fact]
    public async Task Write_StoresARetryOnce_InTheSameBatchAndInALaterOne()
    {
        var (tenant, events) = await NewSiteAsync();
        var view = events.View(0);

        await _store.WriteAsync([view, view with { OccurredAt = view.OccurredAt.AddSeconds(2) }], Token);
        await _store.WriteAsync([view with { OccurredAt = view.OccurredAt.AddSeconds(5) }], Token);

        Assert.Equal(1, await CountAsync("events", tenant));
        Assert.Equal(1, await database.ScalarAsync<int>($"select views from visits where site_id = '{tenant.SiteId}'"));
    }

    [Fact]
    public async Task Write_AcceptsTheSameIdAndTimeInTwoWorkspaces()
    {
        var (first, events) = await NewSiteAsync();
        var (second, otherEvents) = await NewSiteAsync();
        var view = events.View(0);

        await _store.WriteAsync([view, otherEvents.View(0) with { Id = view.Id }], Token);

        Assert.Equal(1, await CountAsync("events", first));
        Assert.Equal(1, await CountAsync("events", second));
    }

    [Fact]
    public async Task Visit_ContinuesAcrossBatchesAndHours_UntilThirtyMinutesPass()
    {
        var (tenant, events) = await NewSiteAsync();
        foreach (var minute in new[] { 55, 65, 95, 126 })
        {
            await _store.WriteAsync([events.View(minute)], Token);
        }

        Assert.Equal(2, await CountAsync("visits", tenant));
        Assert.Equal(3, await database.ScalarAsync<int>($"select max(views) from visits where site_id = '{tenant.SiteId}'"));
    }

    [Fact]
    public async Task Visit_TakesLateEvents()
    {
        var (tenant, events) = await NewSiteAsync();

        await _store.WriteAsync([events.View(20)], Token);
        await _store.WriteAsync([events.View(0), events.Custom(5, "signup")], Token);

        Assert.Equal(1, await CountAsync("visits", tenant));
        Assert.Equal(20L, await database.ScalarAsync<long>(
            $"select (extract(epoch from ended_at - started_at) / 60)::bigint from visits where site_id = '{tenant.SiteId}' and custom_events = 1"));
    }

    [Fact]
    public async Task Identify_KeepsTheAnonymousSession_WithoutCountingAsActivity()
    {
        var (tenant, events) = await NewSiteAsync();

        await _store.WriteAsync([events.View(0)], Token);
        await _store.WriteAsync([events.Identify(1, "ada", null, new EventProperty("plan", PropertyKind.Text, "free"))], Token);
        await _store.WriteAsync([events.View(2, distinctId: "ada"), events.Identify(50, "ada", null, new EventProperty("plan", PropertyKind.Text, "pro"))], Token);

        Assert.Equal(1, await CountAsync("sessions", tenant));
        Assert.Equal(2, await CountAsync("events", tenant));
        Assert.Equal(1, await CountAsync("visits", tenant));
        Assert.Equal("ada", await database.ScalarAsync<string>($"select distinct_id from sessions where site_id = '{tenant.SiteId}'"));
        Assert.Equal("pro", await database.ScalarAsync<string>($"select text_value from session_properties where site_id = '{tenant.SiteId}'"));
    }

    [Fact]
    public async Task Identify_WithAnotherIdentity_OpensASeparateSession()
    {
        var (tenant, events) = await NewSiteAsync();

        await _store.WriteAsync([events.View(0, distinctId: "ada"), events.View(1, distinctId: "bob")], Token);
        await _store.WriteAsync([events.View(2, distinctId: "bob"), events.View(3)], Token);

        Assert.Equal(2, await CountAsync("sessions", tenant));
        Assert.Equal(2L, await database.ScalarAsync<long>(
            $"select count(*) from events join sessions on sessions.id = events.session_id where events.site_id = '{tenant.SiteId}' and distinct_id = 'bob'"));
    }

    [Fact]
    public async Task Write_KeepsPropertiesAndRevenue()
    {
        var (tenant, events) = await NewSiteAsync();
        var purchase = events.Custom(0, "purchase") with
        {
            Properties = [new("revenue", PropertyKind.Number, null, 19.99m), new("at", PropertyKind.Date, null, Date: EventBuilder.Start)],
            Revenue = new RevenueAmount(19.99m, "EUR"),
        };

        await _store.WriteAsync([purchase], Token);

        Assert.Equal(2, await CountAsync("event_properties", tenant));
        Assert.Equal(19.99m, await database.ScalarAsync<decimal>($"select amount from revenue where site_id = '{tenant.SiteId}' and currency = 'EUR'"));
    }

    [Fact]
    public async Task Write_CreatesPartitionsForHistoricalMonths()
    {
        var (tenant, events) = await NewSiteAsync();

        await _store.WriteAsync([events.View(0) with { OccurredAt = new(2011, 2, 28, 23, 59, 59, TimeSpan.Zero) }], Token);

        Assert.Equal("events_2011_02", await database.ScalarAsync<string>($"select tableoid::regclass::text from events where site_id = '{tenant.SiteId}'"));
    }

    [Fact]
    public async Task ConcurrentWriters_AgreeOnOneSessionAndOneVisit()
    {
        var (tenant, events) = await NewSiteAsync();
        var sessions = Enumerable.Range(0, 5).Select(static _ => Guid.NewGuid()).ToArray();

        await Parallel.ForEachAsync(
            Enumerable.Range(0, 24),
            Token,
            async (batch, token) => await _store.WriteAsync([.. sessions.Reverse().Select(session => events.View(batch % 10, session))], token));

        Assert.Equal(sessions.Length, await CountAsync("sessions", tenant));
        Assert.Equal(sessions.Length, await CountAsync("visits", tenant));
        Assert.Equal(24L * sessions.Length, await database.ScalarAsync<long>($"select sum(views) from visits where site_id = '{tenant.SiteId}'"));
    }

    [Fact]
    public async Task Write_ReportsAnUnreachableDatabaseAsUnavailable()
    {
        await using var unreachable = new CollectorDataSource(new DatabaseOptions { CollectorConnection = "Host=127.0.0.1;Port=1;Username=a;Password=b" });

        await Assert.ThrowsAsync<EventStoreUnavailableException>(() => new PostgresEventStore(unreachable).WriteAsync([], Token));
    }

    private async Task<(TestTenant Tenant, EventBuilder Events)> NewSiteAsync()
    {
        var tenant = await database.CreateTenantAsync();
        return (tenant, new(tenant));
    }

    private Task<int> CountAsync(string table, TestTenant tenant) =>
        database.ScalarAsync<int>($"select count(*)::integer from {table} where site_id = '{tenant.SiteId}'");
}
