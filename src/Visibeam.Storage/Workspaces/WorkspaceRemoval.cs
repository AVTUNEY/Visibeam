using Microsoft.EntityFrameworkCore;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Workspaces;

internal static class WorkspaceRemoval
{
    public static async Task MarkAsync(TenantSession session, Workspace workspace, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await session.Configuration.Sites.ExecuteUpdateAsync(change => change.SetProperty(static site => site.DeletedAt, now), cancellationToken);
        await session.Configuration.Invitations.ExecuteDeleteAsync(cancellationToken);
        await session.Configuration.Memberships.ExecuteDeleteAsync(cancellationToken);
        workspace.DeletedAt = now;
        workspace.Slug = $"{workspace.Id:N}";
    }
}
