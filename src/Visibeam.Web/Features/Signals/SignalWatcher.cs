namespace Visibeam.Web.Features.Signals;

internal sealed partial class SignalWatcher(SignalRun run, SignalOptions options, TimeProvider clock, ILogger<SignalWatcher> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (options.Enabled && !stoppingToken.IsCancellationRequested)
        {
            try
            {
                await run.RunAsync(stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                WatchInterrupted(exception);
            }

            await Task.Delay(TimeSpan.FromSeconds(options.IntervalSeconds), clock, stoppingToken);
        }
    }

    [LoggerMessage(3101, LogLevel.Warning, "Alerts and scheduled reports could not be checked. The next try is in a moment.")]
    private partial void WatchInterrupted(Exception exception);
}
