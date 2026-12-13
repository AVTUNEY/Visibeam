using Visibeam.Domain.Events;
using Visibeam.Ingestion.Events;
using Visibeam.Storage.Events;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Plans;

public sealed class UsageCountTests(TestDatabase database)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task StoredEvents_AreCountedExactlyOnceAlsoAfterAReplay()
    {
        var tenant = await database.CreateTenantAsync();
        var events = new EventBuilder(tenant);
        CollectedEvent[] batch =
        [
            events.View(0), events.Custom(1, "buy"), events.Identify(2, "ada"), events.Vitals(3, new(1, 1, 1, 1, 1)), events.Error(4, "broken"),
        ];

        await StoreAsync([.. batch, batch[0]]);
        await StoreAsync(batch);
        await StoreAsync([batch[1], events.View(5)]);

        Assert.Equal(6, await UsedAsync(tenant));
        Assert.Equal(1L, await database.ScalarAsync<long>(
            $"select count(distinct day) from event_usage where workspace_id = '{tenant.Access.WorkspaceId}' and day = (now() at time zone 'UTC')::date"));
    }

    [Fact]
    public async Task ParallelWriters_LoseNothing()
    {
        var (mine, theirs) = (await database.CreateTenantAsync(), await database.CreateTenantAsync());
        var (first, second) = (new EventBuilder(mine), new EventBuilder(theirs));

        await Task.WhenAll(Enumerable.Range(0, 24).Select(index => StoreAsync(
            index % 2 == 0
                ? [first.View(index, Guid.NewGuid()), second.View(index, Guid.NewGuid()), second.View(index, Guid.NewGuid())]
                : [second.View(index, Guid.NewGuid()), first.View(index, Guid.NewGuid())])));

        Assert.Equal((24, 36), (await UsedAsync(mine), await UsedAsync(theirs)));
    }

    [Fact]
    public async Task ARefusedBatch_CountsNothing()
    {
        var tenant = await database.CreateTenantAsync();
        var events = new EventBuilder(tenant);
        var broken = events.Custom(1, "buy") with { Properties = [new EventProperty("a", PropertyKind.Text, "nul\0")] };

        await Assert.ThrowsAnyAsync<Exception>(() => StoreAsync([events.View(0), broken]));

        Assert.Equal(0, await UsedAsync(tenant));
        await StoreAsync([events.View(0)]);
        Assert.Equal(1, await UsedAsync(tenant));
    }

    [Fact]
    public async Task ASiteThatMoved_CountsForItsNewWorkspace()
    {
        var (source, receiver) = (await database.CreateTenantAsync(), await database.CreateTenantAsync());
        await StoreAsync([new EventBuilder(source).View(0)]);
        await database.ExecuteAsync($"update sites set workspace_id = '{receiver.Access.WorkspaceId}' where id = '{source.SiteId}'");

        await StoreAsync([new EventBuilder(source).View(1)]);

        Assert.Equal((1, 1), (await UsedAsync(source), await UsedAsync(receiver)));
    }

    private Task StoreAsync(IReadOnlyList<CollectedEvent> events) => new PostgresEventStore(database.Collector).WriteAsync(events, Token);

    private async Task<long> UsedAsync(TestTenant tenant) =>
        await database.ScalarAsync<long>($"select coalesce(sum(events), 0)::bigint from event_usage where workspace_id = '{tenant.Access.WorkspaceId}'");
}
