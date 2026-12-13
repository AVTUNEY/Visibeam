using Microsoft.Extensions.Time.Testing;
using Visibeam.Storage.Sites;
using Visibeam.Testing;

namespace Visibeam.Storage.Tests.Plans;

public sealed class QuotaTests(TestDatabase database)
{
    private static readonly DateTimeOffset _now = new(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(100, 20, 119, false)]
    [InlineData(100, 20, 120, true)]
    [InlineData(100, 0, 100, true)]
    [InlineData(null, 0, 1_000_000, false)]
    public async Task Sites_AreRefusedWhenTheReserveIsUsedUp(int? quota, int grace, long used, bool isRefused)
    {
        var tenant = await database.CreateTenantAsync();
        await database.GiveAsync(tenant, new() { MonthlyEvents = quota, GraceEvents = grace });
        await database.UseEventsAsync(tenant, new(2026, 11, 30), 5_000_000);
        await database.UseEventsAsync(tenant, new(2026, 12, 1), used);

        var sites = await new PostgresSiteSource(database.Collector, new FakeTimeProvider(_now)).LoadAsync(Token);

        DateTimeOffset? expected = isRefused ? new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero) : null;
        Assert.Equal(expected, sites.Single(site => site.Id == tenant.SiteId).RefusedUntil);
    }
}
