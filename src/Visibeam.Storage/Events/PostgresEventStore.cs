using System.Collections.Concurrent;
using Npgsql;
using Visibeam.Ingestion.Events;

namespace Visibeam.Storage.Events;

internal sealed class PostgresEventStore(CollectorDataSource database) : IEventStore
{
    private const string DataExceptionClass = "22";
    private const string IntegrityViolationClass = "23";

    public static IReadOnlyList<string> EnsurePartitions { get; } = ["select ensure_event_partitions($1)", "select ensure_monitoring_partitions($1)"];

    private readonly ConcurrentDictionary<DateOnly, bool> _knownMonths = new();

    public async Task WriteAsync(IReadOnlyList<CollectedEvent> events, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await database.Source.OpenConnectionAsync(cancellationToken);
            try
            {
                await StoreAsync(connection, events, cancellationToken);
            }
            catch (PostgresException exception) when (exception.SqlState is PostgresErrorCodes.CheckViolation or PostgresErrorCodes.DeadlockDetected)
            {
                _knownMonths.Clear();
                await StoreAsync(connection, events, cancellationToken);
            }
        }
        catch (Exception exception) when (IsUnavailable(exception))
        {
            throw new EventStoreUnavailableException("The database did not accept the batch.", exception);
        }
    }

    private async Task StoreAsync(NpgsqlConnection connection, IReadOnlyList<CollectedEvent> events, CancellationToken cancellationToken)
    {
        await EnsurePartitionsAsync(connection, events, cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await WriteAsync(new(connection, transaction, cancellationToken), events);
        await transaction.CommitAsync(cancellationToken);
    }

    private static async Task WriteAsync(WriteScope scope, IReadOnlyList<CollectedEvent> events)
    {
        if (events.Count == 0)
        {
            await scope.ExecuteAsync("select 1");
            return;
        }

        var placed = await ReceiptTable.KeepNewAsync(scope, events);
        if (placed.Count == 0)
        {
            return;
        }

        await SessionResolver.ResolveAsync(scope, placed);
        await VisitTable.AssignAsync(scope, placed);
        await EventTable.WriteAsync(scope, placed);
        await PropertyTables.WriteAsync(scope, placed);
        await VitalsTable.WriteAsync(scope, placed);
        await ErrorTables.WriteAsync(scope, placed);
        await UsageTable.CountAsync(scope, placed);
    }

    private async Task EnsurePartitionsAsync(NpgsqlConnection connection, IReadOnlyList<CollectedEvent> events, CancellationToken cancellationToken)
    {
        foreach (var month in events.Select(static item => MonthOf(item.OccurredAt)).Distinct().Where(month => !_knownMonths.ContainsKey(month)))
        {
            foreach (var ensure in EnsurePartitions)
            {
                await using var command = new NpgsqlCommand(ensure, connection) { Parameters = { new() { Value = month } } };
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            _knownMonths[month] = true;
        }
    }

    private static DateOnly MonthOf(DateTimeOffset moment) => new(moment.UtcDateTime.Year, moment.UtcDateTime.Month, 1);

    private static bool IsUnavailable(Exception exception) => exception switch
    {
        PostgresException postgres => !postgres.SqlState.StartsWith(DataExceptionClass, StringComparison.Ordinal)
            && !postgres.SqlState.StartsWith(IntegrityViolationClass, StringComparison.Ordinal),
        NpgsqlException or TimeoutException or IOException => true,
        _ => false,
    };
}
