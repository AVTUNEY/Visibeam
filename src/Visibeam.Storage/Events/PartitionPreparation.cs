using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Visibeam.Storage.Events;

internal sealed partial class PartitionPreparation(
    CollectorDataSource database, TimeProvider clock, ILogger<PartitionPreparation> logger) : BackgroundService
{
    public static TimeSpan Ahead { get; } = TimeSpan.FromDays(10);

    private static readonly TimeSpan _interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_interval, clock);
        do
        {
            try
            {
                await RunAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                PreparationFailed(exception);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    internal async Task RunAsync(CancellationToken cancellationToken)
    {
        foreach (var ensure in PostgresEventStore.EnsurePartitions)
        {
            await using var command = database.Source.CreateCommand(ensure);
            command.Parameters.Add(new() { Value = DateOnly.FromDateTime((clock.GetUtcNow() + Ahead).UtcDateTime) });
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    [LoggerMessage(2102, LogLevel.Warning, "The partitions of the next month could not be prepared. It will be tried again.")]
    private partial void PreparationFailed(Exception exception);
}
