using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Visibeam.Storage.Events;

internal sealed partial class ReceiptCleanup(CollectorDataSource database, TimeProvider clock, ILogger<ReceiptCleanup> logger) : BackgroundService
{
    private const int SliceSize = 5_000;
    private const string DeleteSlice =
        """
        delete from event_receipts
        where ctid = any (array(select ctid from event_receipts where received_at < $1 limit $2))
        """;

    private static readonly TimeSpan _keptFor = TimeSpan.FromDays(14);
    private static readonly TimeSpan _interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_interval, clock);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await RunAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                CleanupFailed(exception);
            }
        }
    }

    internal async Task RunAsync(CancellationToken cancellationToken)
    {
        var oldest = (clock.GetUtcNow() - _keptFor).UtcDateTime;
        int deleted;
        do
        {
            await using var command = database.Source.CreateCommand(DeleteSlice);
            command.Parameters.Add(new() { Value = oldest });
            command.Parameters.Add(new() { Value = SliceSize });
            deleted = await command.ExecuteNonQueryAsync(cancellationToken);
        }
        while (deleted == SliceSize);
    }

    [LoggerMessage(2101, LogLevel.Error, "Old event receipts could not be deleted. It will be tried again.")]
    private partial void CleanupFailed(Exception exception);
}
