namespace Visibeam.Load.Collecting;

internal sealed class OpenLoop(HttpClient client, LoadSettings settings, IReadOnlyList<Guid> sites, TimeProvider clock)
{
    private const int Pacers = 4;

    private static readonly TimeSpan _tick = TimeSpan.FromMilliseconds(1);

    public async Task<StepResult> RunAsync(int rate, TimeSpan length, CancellationToken cancellationToken)
    {
        var result = new StepResult();
        var startedAt = clock.GetTimestamp();
        await Task.WhenAll(Enumerable.Range(0, Pacers).Select(pacer => Task.Run(
            () => PaceAsync(new(sites, HashCode.Combine(settings.Seed, rate, pacer)), (double)rate / Pacers, length, startedAt, result, cancellationToken),
            cancellationToken)));
        return result;
    }

    private async Task PaceAsync(Traffic traffic, double rate, TimeSpan length, long startedAt, StepResult result, CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(_tick, clock);
        var pending = new List<Task>((int)(rate * length.TotalSeconds) + 1);
        var total = (int)(rate * length.TotalSeconds);
        while (pending.Count < total && await timer.WaitForNextTickAsync(cancellationToken))
        {
            var due = Math.Min(total, (int)(clock.GetElapsedTime(startedAt).TotalSeconds * rate));
            while (pending.Count < due)
            {
                var plannedAt = TimeSpan.FromSeconds(pending.Count / rate);
                pending.Add(SendAsync(traffic.Next(settings.Url), plannedAt, startedAt, result, cancellationToken));
            }
        }

        await Task.WhenAll(pending);
    }

    private async Task SendAsync(HttpRequestMessage request, TimeSpan plannedAt, long startedAt, StepResult result, CancellationToken cancellationToken)
    {
        try
        {
            using (request)
            {
                using var response = await client.SendAsync(request, cancellationToken);
                if (response.IsSuccessStatusCode)
                {
                    result.Accept(clock.GetElapsedTime(startedAt) - plannedAt);
                }
                else
                {
                    result.Fail($"HTTP {(int)response.StatusCode}");
                }
            }
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            result.Fail(exception.GetType().Name);
        }
    }
}
