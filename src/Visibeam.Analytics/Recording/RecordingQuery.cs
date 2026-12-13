using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Recording;

public static class RecordingQuery
{
    private static readonly string _one =
        $"select {RecordingSql.Columns} from recordings {RecordingSql.Sessions} where recordings.site_id = $1 and recordings.visit_id = $2";

    private static readonly string _ofSession =
        $"""
        select {RecordingSql.Columns} from recordings {RecordingSql.Sessions}
        where recordings.site_id = $1 and recordings.session_id = $2
        order by recordings.started_at desc, recordings.visit_id
        limit $3
        """;

    public static async Task<RecordingRow?> FindAsync(TenantSession session, Guid siteId, Guid visitId, CancellationToken cancellationToken) =>
        await RunAsync(session, _one, [siteId, visitId], cancellationToken) is [var recording, ..] ? recording : null;

    public static Task<IReadOnlyList<RecordingRow>> OfSessionAsync(
        TenantSession session, Guid siteId, Guid sessionId, int most, CancellationToken cancellationToken) =>
        RunAsync(session, _ofSession, [siteId, sessionId, most], cancellationToken);

    private static async Task<IReadOnlyList<RecordingRow>> RunAsync(
        TenantSession session, string sql, object[] values, CancellationToken cancellationToken)
    {
        await using var command = session.Command(sql);
        foreach (var value in values)
        {
            command.Parameters.Add(new() { Value = value });
        }

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<RecordingRow>();
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(RecordingSql.Read(reader));
        }

        return rows;
    }
}
