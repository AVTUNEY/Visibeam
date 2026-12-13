using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Visibeam.Ingestion.Queueing;
using Visibeam.Ingestion.Spooling;

namespace Visibeam.Ingestion.Reporting;

internal sealed partial class CollectorReporter(
    CollectionOptions options,
    CollectorTotals totals,
    EventIntake queue,
    EventSpool spool,
    ICollectorReportStore store,
    TimeProvider clock,
    ILogger<CollectorReporter> logger) : BackgroundService
{
    private const string IdentityFile = "collector.id";

    private static readonly TimeSpan _interval = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan _window = TimeSpan.FromMinutes(1);

    private readonly Queue<(DateTimeOffset At, long Stored)> _history = new();
    private readonly DateTimeOffset _startedAt = clock.GetUtcNow();

    private Guid? _id;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_interval, clock);
        do
        {
            try
            {
                await ReportAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                ReportFailed(exception.GetType().Name);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    internal Task ReportAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var stored = totals.Stored;
        while (_history.TryPeek(out var oldest) && now - oldest.At > _window)
        {
            _history.Dequeue();
        }

        var recent = stored - (_history.TryPeek(out var first) ? first.Stored : 0);
        _history.Enqueue((now, stored));
        var (files, bytes) = spool.Pending();
        return store.SaveAsync(
            new(_id ??= Identity(), Environment.MachineName, _startedAt, now, recent)
            {
                Stored = stored,
                Spooled = totals.Spooled,
                Unavailable = totals.Unavailable,
                OverQuota = totals.OverQuota,
                Invalid = totals.Invalid,
                Unstorable = totals.Unstorable,
                QueueDepth = queue.Depth,
                QueueCapacity = options.QueueCapacity,
                SpoolFiles = files,
                SpoolBytes = bytes,
                SpoolLimit = options.MaxSpoolBytes,
                SetAsideFiles = spool.CountSetAside(),
                LastFailureAt = totals.LastFailureAt,
                LastReplayAt = totals.LastReplayAt,
                LastReplayEvents = totals.LastReplayEvents,
            },
            cancellationToken);
    }

    private Guid Identity()
    {
        try
        {
            Directory.CreateDirectory(options.SpoolDirectory);
            var file = Path.Combine(options.SpoolDirectory, IdentityFile);
            if (File.Exists(file) && Guid.TryParse(File.ReadAllText(file), out var known))
            {
                return known;
            }

            var id = Guid.CreateVersion7(clock.GetUtcNow());
            File.WriteAllText(file, id.ToString());
            return id;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Guid.CreateVersion7(clock.GetUtcNow());
        }
    }

    [LoggerMessage(1401, LogLevel.Warning, "The state of this collector could not be reported ({Fault}). It will be tried again.")]
    private partial void ReportFailed(string fault);
}
