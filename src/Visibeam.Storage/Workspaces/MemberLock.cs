using Microsoft.EntityFrameworkCore;
using Visibeam.Domain.Accounts;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Workspaces;

internal static class MemberLock
{
    public static async Task<Workspace?> TakeAsync(TenantSession session, CancellationToken cancellationToken) =>
        await session.Configuration.Workspaces
            .FromSql($"select * from workspaces where id = {session.Access.WorkspaceId} and deleted_at is null for no key update")
            .SingleOrDefaultAsync(cancellationToken);

    public static async Task<Workspace?> TakeAsync(TenantSession session, WorkspaceRight right, CancellationToken cancellationToken) =>
        session.Access.Allows(right) && await TakeAsync(session, cancellationToken) is { } workspace
            && (session.Access.PersonId is null || await StillHoldsAsync(session, cancellationToken))
            ? workspace
            : null;

    public static Task<bool> HasOtherOwnerAsync(TenantSession session, Guid personId, CancellationToken cancellationToken) =>
        session.Configuration.Memberships
            .Where(membership => membership.Role == WorkspaceRole.Owner && membership.PersonId != personId)
            .Join(session.Configuration.People, static membership => membership.PersonId, static person => person.Id, static (_, person) => person)
            .AnyAsync(static person => person.DisabledAt == null && person.Role != InstallationRole.ViewOnly, cancellationToken);

    private static async Task<bool> StillHoldsAsync(TenantSession session, CancellationToken cancellationToken)
    {
        var role = await session.Configuration.Memberships
            .Where(membership => membership.PersonId == session.Access.PersonId)
            .Select(static membership => (WorkspaceRole?)membership.Role)
            .SingleOrDefaultAsync(cancellationToken);
        return role >= session.Access.Role;
    }
}
