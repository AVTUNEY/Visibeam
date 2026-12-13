using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Erasing;

internal sealed partial class SiteErasureService(SiteErasure erasure, WorkSignal<SiteErasure> signal, ILogger<SiteErasureService> logger) : BackgroundService
{
    private static readonly TimeSpan _interval = TimeSpan.FromSeconds(20);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await erasure.RunAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                ErasureInterrupted(exception);
            }

            await signal.WaitAsync(_interval, stoppingToken);
        }
    }

    [LoggerMessage(2201, LogLevel.Warning, "Removing the data of a site was interrupted. It continues in a moment.")]
    private partial void ErasureInterrupted(Exception exception);
}
