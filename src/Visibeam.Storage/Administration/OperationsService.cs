using System.Globalization;
using Npgsql;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Administration;

public sealed class OperationsService(WebDataSource database, TimeProvider clock)
{
    private const string Collectors =
        """
        select id, name, started_at, reported_at, stored_last_minute, stored, spooled, unavailable, over_quota, invalid, unstorable,
            queue_depth, queue_capacity, spool_files, spool_bytes, spool_limit, set_aside_files, last_failure_at, last_replay_at, last_replay_events
        from collector_reports order by name, id
        """;

    private const string Partitions =
        """
        select pg_database_size(current_database()),
            coalesce(sum(pg_total_relation_size(child.oid)) filter (where parent.relname = 'events'), 0)::bigint,
            min(right(child.relname, 7)) filter (where parent.relname = 'events'),
            coalesce(bool_or(child.relname = 'events_' || $1), false)
        from pg_inherits
        join pg_class as child on child.oid = pg_inherits.inhrelid
        join pg_class as parent on parent.oid = pg_inherits.inhparent
        where parent.relkind = 'p' and parent.relnamespace = 'public'::regnamespace
        """;

    private const string MonthName = "yyyy_MM";

    private readonly Administrators _administrators = new(database);

    public async Task<OperationsOverview?> ReadAsync(Guid actorId, CancellationToken cancellationToken)
    {
        if (await _administrators.OpenAsync(actorId, cancellationToken) is not { Session: var session })
        {
            return null;
        }

        await using (session)
        {
            var now = clock.GetUtcNow();
            var next = DateOnly.FromDateTime(now.UtcDateTime).AddMonths(1) is var later ? new DateOnly(later.Year, later.Month, 1) : default;
            var collectors = await CollectorsAsync(session, cancellationToken);
            await using var command = new NpgsqlCommand(Partitions, session.Connection, session.Transaction)
            {
                Parameters = { new() { Value = next.ToString(MonthName, CultureInfo.InvariantCulture) } },
            };
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            await reader.ReadAsync(cancellationToken);
            DateOnly? oldest = reader.IsDBNull(2) ? null : DateOnly.ParseExact(reader.GetString(2), MonthName, CultureInfo.InvariantCulture);
            return new(now, collectors, reader.GetInt64(0), reader.GetInt64(1), oldest, next, reader.GetBoolean(3));
        }
    }

    private static async Task<IReadOnlyList<CollectorState>> CollectorsAsync(DatabaseSession session, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(Collectors, session.Connection, session.Transaction);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var found = new List<CollectorState>();
        while (await reader.ReadAsync(cancellationToken))
        {
            found.Add(new(reader.GetGuid(0), reader.GetString(1), Moment(reader, 2)!.Value, Moment(reader, 3)!.Value, reader.GetInt64(4))
            {
                Stored = reader.GetInt64(5),
                Spooled = reader.GetInt64(6),
                Unavailable = reader.GetInt64(7),
                OverQuota = reader.GetInt64(8),
                Invalid = reader.GetInt64(9),
                Unstorable = reader.GetInt64(10),
                QueueDepth = reader.GetInt32(11),
                QueueCapacity = reader.GetInt32(12),
                SpoolFiles = reader.GetInt32(13),
                SpoolBytes = reader.GetInt64(14),
                SpoolLimit = reader.GetInt64(15),
                SetAsideFiles = reader.GetInt32(16),
                LastFailureAt = Moment(reader, 17),
                LastReplayAt = Moment(reader, 18),
                LastReplayEvents = reader.GetInt64(19),
            });
        }

        return found;
    }

    private static DateTimeOffset? Moment(NpgsqlDataReader reader, int column) => reader.IsDBNull(column) ? null : reader.GetFieldValue<DateTimeOffset>(column);
}
