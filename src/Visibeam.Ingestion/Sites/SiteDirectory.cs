using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Visibeam.Domain.Sites;

namespace Visibeam.Ingestion.Sites;

public sealed partial class SiteDirectory(ISiteSource source, TimeProvider clock, ILogger<SiteDirectory> logger) : BackgroundService
{
    private static readonly TimeSpan _refreshInterval = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan _missInterval = TimeSpan.FromSeconds(1);

    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private SiteSnapshot? _sites;
    private long _refreshedAt;

    public async ValueTask<SiteLookup> FindAsync(Guid siteId, CancellationToken cancellationToken)
    {
        if (Volatile.Read(ref _sites)?.Find(siteId) is { } site)
        {
            return new(site, IsAvailable: true);
        }

        await RefreshAfterMissAsync(cancellationToken);
        var sites = Volatile.Read(ref _sites);
        return new(sites?.Find(siteId), sites is not null);
    }

    public async ValueTask<SiteLookup> FindAsync(SiteKind kind, string slug, CancellationToken cancellationToken)
    {
        if (Volatile.Read(ref _sites)?.Find(kind, slug) is { } site)
        {
            return new(site, IsAvailable: true);
        }

        await RefreshAfterMissAsync(cancellationToken);
        var sites = Volatile.Read(ref _sites);
        return new(sites?.Find(kind, slug), sites is not null);
    }

    public override void Dispose()
    {
        _refreshLock.Dispose();
        base.Dispose();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_refreshInterval, clock);
        do
        {
            await RefreshAsync(TimeSpan.Zero, stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private Task RefreshAfterMissAsync(CancellationToken cancellationToken) => RefreshAsync(_missInterval, cancellationToken);

    private async Task RefreshAsync(TimeSpan minimumAge, CancellationToken cancellationToken)
    {
        await _refreshLock.WaitAsync(cancellationToken);
        try
        {
            if (_refreshedAt != 0 && clock.GetElapsedTime(_refreshedAt) < minimumAge)
            {
                return;
            }

            _refreshedAt = clock.GetTimestamp();
            var sites = await source.LoadAsync(cancellationToken);
            Volatile.Write(ref _sites, new(sites));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            RefreshFailed(exception);
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    [LoggerMessage(1301, LogLevel.Warning, "The list of sites could not be refreshed. The last known list stays in use.")]
    private partial void RefreshFailed(Exception exception);
}
