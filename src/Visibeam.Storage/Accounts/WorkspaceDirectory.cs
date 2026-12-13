using Microsoft.EntityFrameworkCore;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Accounts;

public sealed class WorkspaceDirectory(WebDataSource database)
{
    public async Task<IReadOnlyList<WorkspaceAccess>> ForPersonAsync(Guid personId, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        await session.SetScopeAsync(DatabaseScopes.Person, personId, cancellationToken);
        var rows = await session.Context.Memberships
            .Where(membership => membership.PersonId == personId)
            .Join(
                session.Context.Workspaces,
                static membership => membership.WorkspaceId,
                static workspace => workspace.Id,
                static (membership, workspace) => new { workspace.Id, workspace.Name, workspace.Slug, membership.Role })
            .OrderBy(static row => row.Name)
            .ToListAsync(cancellationToken);
        return [.. rows.Select(row => new WorkspaceAccess(row.Id, row.Name, row.Slug, row.Role, personId))];
    }

    public async Task<WorkspaceAccess?> FindAsync(Guid personId, string slug, CancellationToken cancellationToken) =>
        (await ForPersonAsync(personId, cancellationToken)).FirstOrDefault(access => access.Slug == slug);
}
