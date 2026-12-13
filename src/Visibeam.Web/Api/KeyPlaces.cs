using Visibeam.Storage.Keys;
using Visibeam.Storage.Plans;
using Visibeam.Storage.Sites;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Web.Api;

internal sealed class KeyPlaces(SiteService sites, PlanService plans)
{
    public async Task<Reading<WorkspaceAccess>> WorkspaceAsync(KeyAccess key, Guid workspaceId, CancellationToken cancellationToken) =>
        key.Workspaces.FirstOrDefault(workspace => workspace.WorkspaceId == workspaceId) is not { } access ? ApiProblems.NotFound
        : await IsClosedAsync(access, cancellationToken) ? ApiProblems.WorkspaceClosed
        : access;

    public async Task<Reading<ApiSite>> SiteAsync(KeyAccess key, Guid siteId, CancellationToken cancellationToken)
    {
        foreach (var access in key.Workspaces)
        {
            if (await sites.FindAsync(access, siteId, cancellationToken) is { } site)
            {
                return await IsClosedAsync(access, cancellationToken) ? ApiProblems.WorkspaceClosed : new ApiSite(access, site);
            }
        }

        return ApiProblems.NotFound;
    }

    public Task<bool> IsClosedAsync(WorkspaceAccess access, CancellationToken cancellationToken) => plans.IsClosedAsync(access, cancellationToken);
}
