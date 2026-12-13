using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Erasing;

internal sealed partial class DataTrimService(DataTrim trim, WorkSignal<DataTrim> signal, ILogger<DataTrimService> logger) : BackgroundService
{
    private static readonly TimeSpan _interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await trim.RunAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                TrimInterrupted(exception);
            }

            await signal.WaitAsync(_interval, stoppingToken);
        }
    }

    [LoggerMessage(2204, LogLevel.Warning, "Removing old data was interrupted. It will be tried again.")]
    private partial void TrimInterrupted(Exception exception);
}
