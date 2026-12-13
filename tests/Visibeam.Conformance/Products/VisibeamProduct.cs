using System.Net;
using System.Net.Http.Json;
using Visibeam.Conformance.Comparing;
using Visibeam.Domain.Sites;
using Visibeam.Storage.Sites;
using Visibeam.Testing;

namespace Visibeam.Conformance.Products;

internal sealed class VisibeamProduct(TestDatabase database, BucketLabels labels) : IProduct
{
    public const string CollectPath = "/api/collect";

    private static readonly TimeSpan _pause = TimeSpan.FromMilliseconds(200);

    private readonly string _spool = Directory.CreateTempSubdirectory("conformance").FullName;

    private CollectorHost? _host;
    private HttpClient? _collector;
    private HttpClient? _visitor;

    public string Name => "visibeam";

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _host = new(database.Options.CollectorConnection, _spool, geoDatabasePath: ReferenceContainer.GeoDatabasePath);
        _collector = _host.CreateClient();
        _visitor = _host.CreateClient(new() { AllowAutoRedirect = false });
        return Task.CompletedTask;
    }

    public async Task<ISite> CreateSiteAsync(string name, SiteKind kind, bool carriesToken, CancellationToken cancellationToken)
    {
        var tenant = await database.CreateTenantAsync();
        if (kind != SiteKind.Website)
        {
            var service = new TrackedAddressService(database.Sessions, TimeProvider.System);
            var site = (await service.CreateAsync(tenant.Access, new(kind, name, null, TrackedVisit.Destination), cancellationToken)).Site!;
            return new TrackedSite(
                _visitor!, TrackedPaths.Of(kind, site.Slug), new VisibeamSite(_collector!, database, tenant with { SiteId = site.Id }, labels));
        }

        await WaitUntilKnownAsync(tenant.SiteId, cancellationToken);
        return new VisibeamSite(_collector!, database, tenant, labels);
    }

    public async ValueTask DisposeAsync()
    {
        _collector?.Dispose();
        _visitor?.Dispose();
        if (_host is not null)
        {
            await _host.DisposeAsync();
        }

        Directory.Delete(_spool, recursive: true);
    }

    private async Task WaitUntilKnownAsync(Guid siteId, CancellationToken cancellationToken)
    {
        var probe = new { site = siteId, kind = "probe" };
        while (true)
        {
            using var response = await _collector!.PostAsJsonAsync(CollectPath, probe, cancellationToken);
            if (response.StatusCode != HttpStatusCode.NotFound)
            {
                return;
            }

            await Task.Delay(_pause, cancellationToken);
        }
    }
}
