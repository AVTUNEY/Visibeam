using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Sessions;

public static class LinkedSessionsQuery
{
    private const int VisitorColumn = 4;

    private static readonly string _text =
        $"""
        select sessions.id, sessions.first_seen_at, sessions.last_seen_at, count(*) over (), {VisitorSql.Columns("sessions")}
        from sessions
        join sessions as known on known.site_id = sessions.site_id and known.distinct_id = sessions.distinct_id and known.id <> sessions.id
        where known.site_id = $1 and known.id = $2
        order by sessions.last_seen_at desc, sessions.id
        limit $3
        """;

    public static async Task<LinkedSessions> RunAsync(
        TenantSession session, Guid siteId, Guid sessionId, int limit, CancellationToken cancellationToken)
    {
        session.RefuseShares();
        await using var command = session.Command(_text);
        foreach (var value in new object[] { siteId, sessionId, limit })
        {
            command.Parameters.Add(new() { Value = value });
        }

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<LinkedSession>();
        var total = 0L;
        while (await reader.ReadAsync(cancellationToken))
        {
            total = reader.GetInt64(3);
            rows.Add(new(
                reader.GetGuid(0),
                VisitorSql.Read(reader, VisitorColumn),
                reader.GetFieldValue<DateTimeOffset>(1),
                reader.GetFieldValue<DateTimeOffset>(2)));
        }

        return new(rows, total);
    }
}
