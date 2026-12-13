using Visibeam.Domain.Recording;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Recording;

public static class PageSnapshotQuery
{
    private const string Select = "select taken_at, page_width, page_height from page_snapshots where site_id = $1 and path = $2 and width_class = $3";

    public static async Task<PageSnapshot?> RunAsync(
        TenantSession session, Guid siteId, string path, WidthClass width, CancellationToken cancellationToken)
    {
        session.RefuseShares();
        await using var command = session.Command(Select);
        command.Parameters.Add(new() { Value = siteId });
        command.Parameters.Add(new() { Value = path });
        command.Parameters.Add(new() { Value = (short)width });
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken)
            ? new(reader.GetFieldValue<DateTimeOffset>(0), reader.GetInt32(1), reader.GetInt32(2))
            : null;
    }
}
