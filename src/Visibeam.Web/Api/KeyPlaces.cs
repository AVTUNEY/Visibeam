using Visibeam.Storage.Configuration;
using Visibeam.Storage.Keys;
using Visibeam.Storage.Sites;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Web.Api;

internal sealed class KeyPlaces(SiteService sites)
{
    public static WorkspaceAccess? Workspace(KeyAccess key, Guid workspaceId) => key.Workspaces.FirstOrDefault(workspace => workspace.WorkspaceId == workspaceId);

    public async Task<ApiSite?> SiteAsync(KeyAccess key, Guid siteId, CancellationToken cancellationToken)
    {
        foreach (var access in key.Workspaces)
        {
            if (await sites.FindAsync(access, siteId, cancellationToken) is { } site)
            {
                return new(access, site);
            }
        }

        return null;
    }
}
