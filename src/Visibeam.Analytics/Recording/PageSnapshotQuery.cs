using Npgsql;
using Visibeam.Domain.Recording;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Recording;

public static class PageSnapshotQuery
{
    private const string Of = "from page_snapshots where site_id = $1 and path = $2 and width_class = $3";

    public static async Task<PageSnapshot?> FindAsync(
        TenantSession session, Guid siteId, string path, WidthClass width, CancellationToken cancellationToken)
    {
        await using var command = Command(session, $"select taken_at, page_width, page_height {Of}", siteId, path, width);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken)
            ? new(reader.GetFieldValue<DateTimeOffset>(0), reader.GetInt32(1), reader.GetInt32(2))
            : null;
    }

    public static async Task<byte[]?> ContentAsync(
        TenantSession session, Guid siteId, string path, WidthClass width, CancellationToken cancellationToken)
    {
        await using var command = Command(session, $"select content {Of}", siteId, path, width);
        return await command.ExecuteScalarAsync(cancellationToken) as byte[];
    }

    private static NpgsqlCommand Command(TenantSession session, string sql, Guid siteId, string path, WidthClass width)
    {
        var command = session.Command(sql);
        command.Parameters.Add(new() { Value = siteId });
        command.Parameters.Add(new() { Value = path });
        command.Parameters.Add(new() { Value = (short)width });
        return command;
    }
}
