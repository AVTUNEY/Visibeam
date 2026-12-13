using Visibeam.Domain.Recording;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Recording;

public static class PageContentQuery
{
    private const string Select = "select content from page_snapshots where site_id = $1 and path = $2 and width_class = $3";

    public static async Task<byte[]?> RunAsync(TenantSession session, Guid siteId, string path, WidthClass width, CancellationToken cancellationToken)
    {
        session.RefuseShares();
        await using var command = session.Command(Select);
        command.Parameters.Add(new() { Value = siteId });
        command.Parameters.Add(new() { Value = path });
        command.Parameters.Add(new() { Value = (short)width });
        return await command.ExecuteScalarAsync(cancellationToken) as byte[];
    }
}
