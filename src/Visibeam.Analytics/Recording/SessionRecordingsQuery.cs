using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Recording;

public static class SessionRecordingsQuery
{
    private static readonly string _text =
        $"""
        select {RecordingSql.Columns} from recordings {RecordingSql.Joins}
        where recordings.site_id = $1 and recordings.session_id = $2
        order by recordings.started_at desc, recordings.visit_id
        limit $3
        """;

    public static async Task<IReadOnlyList<RecordingRow>> RunAsync(
        TenantSession session, Guid siteId, Guid sessionId, int most, CancellationToken cancellationToken)
    {
        session.RefuseShares();
        return await RecordingSql.RowsAsync(session, _text, [siteId, sessionId, most], cancellationToken);
    }
}
