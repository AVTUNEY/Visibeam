using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Recording;

public static class RecordingQuery
{
    private static readonly string _text =
        $"select {RecordingSql.Columns} from recordings {RecordingSql.Joins} where recordings.site_id = $1 and recordings.visit_id = $2";

    public static async Task<RecordingRow?> RunAsync(TenantSession session, Guid siteId, Guid visitId, CancellationToken cancellationToken)
    {
        session.RefuseShares();
        return await RecordingSql.RowsAsync(session, _text, [siteId, visitId], cancellationToken) is [var recording, ..] ? recording : null;
    }
}
