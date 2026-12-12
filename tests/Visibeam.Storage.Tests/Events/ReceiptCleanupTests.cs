using Microsoft.Extensions.Logging.Abstractions;
using Visibeam.Storage.Events;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Events;

public sealed class ReceiptCleanupTests(TestDatabase database)
{
    [Fact]
    public async Task Run_DeletesOnlyReceiptsOlderThanFourteenDays()
    {
        var tenant = await database.CreateTenantAsync();
        await AddReceiptsAsync(tenant, 6_000, "14 days 1 minute");
        await AddReceiptsAsync(tenant, 3, "13 days 23 hours");

        await new ReceiptCleanup(database.Collector, TimeProvider.System, NullLogger<ReceiptCleanup>.Instance).RunAsync(TestContext.Current.CancellationToken);

        Assert.Equal(3L, await database.ScalarAsync<long>($"select count(*) from event_receipts where site_id = '{tenant.SiteId}'"));
    }

    private Task AddReceiptsAsync(TestTenant tenant, int count, string age) => database.ExecuteAsync(
        $"""
        insert into event_receipts (workspace_id, site_id, event_id, received_at)
        select '{tenant.Access.WorkspaceId}', '{tenant.SiteId}', gen_random_uuid(), now() - interval '{age}' from generate_series(1, {count})
        """);
}
