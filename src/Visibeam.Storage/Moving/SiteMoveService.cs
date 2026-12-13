using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Moving;

internal sealed partial class SiteMoveService(SiteMove move, WorkSignal<SiteMove> signal, ILogger<SiteMoveService> logger) : BackgroundService
{
    private static readonly TimeSpan _interval = TimeSpan.FromSeconds(20);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await move.RunAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                MoveInterrupted(exception);
            }

            await signal.WaitAsync(_interval, stoppingToken);
        }
    }

    [LoggerMessage(2301, LogLevel.Warning, "Moving a site to another workspace was interrupted. It continues in a moment.")]
    private partial void MoveInterrupted(Exception exception);
}
