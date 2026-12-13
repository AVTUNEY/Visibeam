using Microsoft.EntityFrameworkCore;
using Visibeam.Domain.Accounts;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Erasing;
using Visibeam.Storage.Tenancy;
using Visibeam.Storage.Workspaces;

namespace Visibeam.Storage.Administration;

public sealed class WorkspaceAdministration(WebDataSource database, TenantSessions sessions, WorkSignal<SiteErasure> erasures, TimeProvider clock)
{
    private readonly Administrators _administrators = new(database);

    public Task<IReadOnlyList<WorkspaceRow>> ListAsync(Guid actorId, CancellationToken cancellationToken) =>
        WalkAsync<WorkspaceRow>(actorId, null, async session =>
        {
            var workspace = await session.Configuration.Workspaces.AsNoTracking().SingleOrDefaultAsync(cancellationToken);
            if (workspace is null)
            {
                return [];
            }

            var owners = await session.Configuration.Memberships.Where(static membership => membership.Role == WorkspaceRole.Owner)
                .Join(session.Configuration.People, static membership => membership.PersonId, static person => person.Id, static (_, person) => person.DisplayName)
                .OrderBy(static name => name)
                .ToListAsync(cancellationToken);
            var members = await session.Configuration.Memberships.CountAsync(cancellationToken);
            var sites = await session.Configuration.Sites.CountAsync(cancellationToken);
            return [new(workspace.Id, workspace.Name, workspace.Slug, workspace.CreatedAt, owners, members, sites, workspace.RequiresSecondFactor)];
        }, cancellationToken);

    public Task<IReadOnlyList<SiteRow>> SitesAsync(Guid actorId, CancellationToken cancellationToken) =>
        WalkAsync<SiteRow>(actorId, null, async session =>
            await session.Configuration.Sites
                .Join(
                    session.Configuration.Workspaces,
                    static site => site.WorkspaceId,
                    static workspace => workspace.Id,
                    static (site, workspace) => new SiteRow(site.Id, site.Name, site.Domain, site.Kind, workspace.Name, site.CreatedAt))
                .ToListAsync(cancellationToken), cancellationToken);

    public async Task<AdministrationProblem> DeleteAsync(Guid actorId, Guid workspaceId, string typedName, CancellationToken cancellationToken)
    {
        if ((await _administrators.WorkspacesAsync(actorId, cancellationToken)).FirstOrDefault(item => item.WorkspaceId == workspaceId) is not { } access
            || await _administrators.OpenAsync(actorId, cancellationToken) is not { Session: var installation, Administrator: var actor })
        {
            return AdministrationProblem.NotAllowed;
        }

        await using (installation)
        {
            await using var session = await sessions.OpenAsync(access, cancellationToken);
            if (await MemberLock.TakeAsync(session, cancellationToken) is not { } workspace)
            {
                return AdministrationProblem.NotFound;
            }

            if (typedName.Trim() != workspace.Name)
            {
                return AdministrationProblem.NameDoesNotMatch;
            }

            var now = clock.GetUtcNow();
            installation.Record(now, new(actor.Id, actor.DisplayName), new(AuditAction.WorkspaceDeleted, workspace.Name));
            await WorkspaceRemoval.MarkAsync(session, workspace, now, cancellationToken);
            await session.CommitAsync(cancellationToken);
            await installation.CommitAsync(cancellationToken);
        }

        erasures.Wake();
        return AdministrationProblem.None;
    }

    public async Task<AdministrationProblem> RequireSecondFactorAsync(Guid actorId, Guid workspaceId, bool isRequired, CancellationToken cancellationToken)
    {
        if ((await _administrators.WorkspacesAsync(actorId, cancellationToken)).FirstOrDefault(item => item.WorkspaceId == workspaceId) is not { } access
            || await _administrators.OpenAsync(actorId, cancellationToken) is not { Session: var installation, Administrator: var actor })
        {
            return AdministrationProblem.NotAllowed;
        }

        await using (installation)
        {
            await using var session = await sessions.OpenAsync(access, cancellationToken);
            if (await MemberLock.TakeAsync(session, cancellationToken) is not { } workspace)
            {
                return AdministrationProblem.NotFound;
            }

            workspace.RequiresSecondFactor = isRequired;
            session.Record(clock.GetUtcNow(), new(actor.Id, actor.DisplayName), PeopleAdministration.RequirementFact(isRequired));
            await session.CommitAsync(cancellationToken);
            return AdministrationProblem.None;
        }
    }

    public async Task<AdministrationProblem> AppointOwnerAsync(Guid actorId, Guid workspaceId, string typedEmail, CancellationToken cancellationToken)
    {
        if ((await _administrators.WorkspacesAsync(actorId, cancellationToken)).FirstOrDefault(item => item.WorkspaceId == workspaceId) is not { } access
            || await _administrators.OpenAsync(actorId, cancellationToken) is not { Session: var installation, Administrator: var actor })
        {
            return AdministrationProblem.NotAllowed;
        }

        await using (installation)
        {
            await using var session = await sessions.OpenAsync(access, cancellationToken);
            var email = EmailAddress.Normalize(typedEmail);
            var found = await session.Configuration.Memberships
                .Join(session.Configuration.People, static member => member.PersonId, static person => person.Id, static (member, person) => new { member, person })
                .SingleOrDefaultAsync(row => row.person.Email == email && row.person.DisabledAt == null, cancellationToken);
            if (await MemberLock.TakeAsync(session, cancellationToken) is null || found is null)
            {
                return AdministrationProblem.NotMember;
            }

            var earlier = found.member.Role;
            found.member.Role = WorkspaceRole.Owner;
            session.Record(clock.GetUtcNow(), new(actor.Id, actor.DisplayName), new(AuditAction.MemberRoleChanged, found.person.DisplayName, $"{earlier}", $"{WorkspaceRole.Owner}"));
            await session.CommitAsync(cancellationToken);
            return AdministrationProblem.None;
        }
    }

    public async Task<IReadOnlyList<AuditRow>?> AuditAsync(Guid actorId, AuditFilter filter, int most, CancellationToken cancellationToken)
    {
        List<AuditRow> rows = [];
        if (await _administrators.OpenAsync(actorId, cancellationToken) is not { Session: var installation })
        {
            return null;
        }

        await using (installation)
        {
            if (filter.WorkspaceId is null)
            {
                rows.AddRange(await AuditQuery.RunAsync(installation.Context, null, null, filter, most, cancellationToken));
            }
        }

        rows.AddRange(await WalkAsync(actorId, filter.WorkspaceId, async session =>
        {
            var name = await session.Configuration.Workspaces.Select(static workspace => workspace.Name).SingleOrDefaultAsync(cancellationToken);
            return await AuditQuery.RunAsync(session.Configuration, session.Access.WorkspaceId, name, filter, most, cancellationToken);
        }, cancellationToken));
        return [.. rows.OrderByDescending(static row => row.OccurredAt).ThenByDescending(static row => row.Id).Take(most)];
    }

    private async Task<IReadOnlyList<T>> WalkAsync<T>(
        Guid actorId, Guid? only, Func<TenantSession, Task<IReadOnlyList<T>>> read, CancellationToken cancellationToken)
    {
        var found = new List<T>();
        foreach (var access in (await _administrators.WorkspacesAsync(actorId, cancellationToken)).Where(item => only is null || item.WorkspaceId == only))
        {
            await using var session = await sessions.OpenAsync(access, cancellationToken);
            found.AddRange(await read(session));
        }

        return found;
    }
}
