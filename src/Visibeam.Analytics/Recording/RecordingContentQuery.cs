using System.Runtime.CompilerServices;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Recording;

public static class RecordingContentQuery
{
    private const string Pieces =
        """
        select chunks.page_id, chunks.content
        from recording_chunks as chunks
        join (
            select page_id, min(started_at) as began_at from recording_chunks where site_id = $1 and visit_id = $2 group by page_id
        ) as pages on pages.page_id = chunks.page_id
        where chunks.site_id = $1 and chunks.visit_id = $2
        order by pages.began_at, chunks.page_id, chunks.number
        """;

    public static async IAsyncEnumerable<RecordingPiece> RunAsync(
        TenantSession session, Guid siteId, Guid visitId, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var command = session.Command(Pieces);
        command.Parameters.Add(new() { Value = siteId });
        command.Parameters.Add(new() { Value = visitId });
        await using var reader = await command.ExecuteReaderAsync(System.Data.CommandBehavior.SequentialAccess, cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            yield return new(reader.GetGuid(0), await reader.GetFieldValueAsync<byte[]>(1, cancellationToken));
        }
    }
}
