using Microsoft.Extensions.DependencyInjection;
using Visibeam.Domain.Reporting;
using Visibeam.Ingestion.Events;
using Visibeam.Storage;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Testing;

public sealed class TestSite(TestDatabase database, TestTenant tenant)
{
    public TestTenant Tenant => tenant;

    public EventBuilder Events { get; } = new(tenant);

    public static async Task<TestSite> CreateAsync(TestDatabase database) => new(database, await database.CreateTenantAsync());

    public async Task StoreAsync(params CollectedEvent[] events)
    {
        await using var services = new ServiceCollection().AddCollectorStorage(database.Options).BuildServiceProvider();
        await services.GetRequiredService<IEventStore>().WriteAsync(events, CancellationToken.None);
    }

    public ReportScope Scope(DateTimeOffset? from = null, DateTimeOffset? until = null, string zone = "UTC", params ReportFilter[] filters) =>
        new(tenant.SiteId, new(from ?? EventBuilder.Start.AddDays(-1), until ?? EventBuilder.Start.AddDays(2)), zone, FilterSet.Of(filters));

    public async Task<T> QueryAsync<T>(Func<TenantSession, Task<T>> query)
    {
        await using var session = await database.Sessions.OpenAsync(tenant.Access, CancellationToken.None);
        return await query(session);
    }

    public ReportScope Scope(FilterSet filters) => Scope() with { Filters = filters };
}
