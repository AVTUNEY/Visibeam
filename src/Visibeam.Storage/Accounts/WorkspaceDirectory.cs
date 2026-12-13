using Microsoft.EntityFrameworkCore;
using Visibeam.Domain.Accounts;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Accounts;

public sealed class WorkspaceDirectory(WebDataSource database)
{
    public async Task<IReadOnlyList<WorkspaceAccess>> ForPersonAsync(Guid personId, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        var person = await session.Context.People.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == personId && item.DisabledAt == null, cancellationToken);
        if (person is null)
        {
            return [];
        }

        await session.SetScopeAsync(DatabaseScopes.Person, personId, cancellationToken);
        var rows = await session.Context.Memberships
            .Where(membership => membership.PersonId == personId)
            .Join(
                session.Context.Workspaces,
                static membership => membership.WorkspaceId,
                static workspace => workspace.Id,
                static (membership, workspace) => new { workspace.Id, workspace.Name, workspace.Slug, membership.Role })
            .OrderBy(static row => row.Name).ThenBy(static row => row.Id)
            .ToListAsync(cancellationToken);
        return [.. rows.Select(row => new WorkspaceAccess(row.Id, row.Name, row.Slug, Held(person.Role, row.Role), personId, person.DisplayName))];
    }

    public async Task<WorkspaceAccess?> FindAsync(Guid personId, string slug, CancellationToken cancellationToken) =>
        (await ForPersonAsync(personId, cancellationToken)).FirstOrDefault(access => access.Slug == slug);

    private static WorkspaceRole Held(InstallationRole everywhere, WorkspaceRole here) =>
        everywhere == InstallationRole.ViewOnly ? WorkspaceRole.Viewer : here;
}
