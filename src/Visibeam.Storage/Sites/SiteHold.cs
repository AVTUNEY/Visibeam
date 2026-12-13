using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Sites;

internal static class SiteHold
{
    private const string Hold = "select 1 from sites where id = $1 for share";

    public static async Task<bool> TakeAsync(TenantSession session, Guid siteId, CancellationToken cancellationToken)
    {
        await using var command = session.Command(Hold);
        command.Parameters.Add(new() { Value = siteId });
        return await command.ExecuteScalarAsync(cancellationToken) is not null;
    }
}
