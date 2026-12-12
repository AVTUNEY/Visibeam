namespace Visibeam.Load.Collecting;

internal static class CollectorLoad
{
    private const int MostConnections = 1_000;

    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(10);

    public static async Task<int> RunAsync(LoadSettings settings, CancellationToken cancellationToken)
    {
        if (settings.SiteIds.Count == 0)
        {
            await Console.Error.WriteLineAsync("Name at least one site: --sites <id>,<id>. The first one gets half of the traffic.");
            return 2;
        }

        using var handler = new SocketsHttpHandler { MaxConnectionsPerServer = MostConnections, UseCookies = false, UseProxy = false };
        using var client = new HttpClient(handler) { Timeout = _timeout };
        var clock = TimeProvider.System;
        var loop = new OpenLoop(client, settings, settings.SiteIds, clock);
        await Console.Out.WriteLineAsync("| Planned/s | Seconds | Answered 200 | Answered/s | p50 ms | p95 ms | p99 ms | Highest ms | Failures |\n|---|---|---|---|---|---|---|---|---|");
        foreach (var rate in settings.RateSteps)
        {
            if (settings.WarmUpSeconds > 0)
            {
                await loop.RunAsync(rate, TimeSpan.FromSeconds(settings.WarmUpSeconds), cancellationToken);
            }

            var startedAt = clock.GetTimestamp();
            var result = await loop.RunAsync(rate, TimeSpan.FromSeconds(settings.Seconds), cancellationToken);
            var seconds = clock.GetElapsedTime(startedAt).TotalSeconds;
            var latency = result.Latencies.Summarise();
            await Console.Out.WriteLineAsync(
                $"| {rate} | {seconds:F1} | {result.Accepted} | {result.Accepted / seconds:F0} | {latency.P50:F1} | {latency.P95:F1} | {latency.P99:F1} | {latency.Highest:F0} | {result.FailureText} |");
        }

        return 0;
    }
}
