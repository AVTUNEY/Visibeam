using Microsoft.EntityFrameworkCore;
using Visibeam.Domain.Accounts;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Workspaces;

public sealed class MemberService(TenantSessions sessions, TimeProvider clock)
{
    public async Task<IReadOnlyList<WorkspaceMember>> ListAsync(WorkspaceAccess access, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        var rows = await session.Configuration.Memberships.AsNoTracking()
            .Join(
                session.Configuration.People,
                static membership => membership.PersonId,
                static person => person.Id,
                static (membership, person) => new { membership, person })
            .OrderByDescending(static row => row.membership.Role).ThenBy(static row => row.person.DisplayName).ThenBy(static row => row.person.Id)
            .ToListAsync(cancellationToken);
        var seesEmail = access.Allows(WorkspaceRight.ManageMembers);
        return
        [
            .. rows.Select(row => new WorkspaceMember(
                row.person.Id,
                row.person.DisplayName,
                seesEmail ? row.person.Email : null,
                row.membership.Role,
                row.person.Role == InstallationRole.ViewOnly,
                row.person.DisabledAt is not null,
                row.membership.CreatedAt)),
        ];
    }

    public async Task<WorkspaceProblem> ChangeRoleAsync(WorkspaceAccess access, Guid personId, WorkspaceRole role, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        var (member, problem) = await FindAsync(session, personId, role, cancellationToken);
        if (member is null)
        {
            return problem;
        }

        var earlier = member.Role;
        if (earlier == role)
        {
            return WorkspaceProblem.None;
        }

        member.Role = role;
        session.Record(clock.GetUtcNow(), new(AuditAction.MemberRoleChanged, await NameAsync(session, personId, cancellationToken), $"{earlier}", $"{role}"));
        await session.CommitAsync(cancellationToken);
        return WorkspaceProblem.None;
    }

    public async Task<WorkspaceProblem> RemoveAsync(WorkspaceAccess access, Guid personId, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        var (member, problem) = await FindAsync(session, personId, null, cancellationToken);
        if (member is null)
        {
            return problem;
        }

        session.Record(clock.GetUtcNow(), new(AuditAction.MemberRemoved, await NameAsync(session, personId, cancellationToken), $"{member.Role}"));
        session.Configuration.Remove(member);
        await session.CommitAsync(cancellationToken);
        return WorkspaceProblem.None;
    }

    public async Task<WorkspaceProblem> LeaveAsync(WorkspaceAccess access, CancellationToken cancellationToken)
    {
        if (access.IsThroughKey)
        {
            return WorkspaceProblem.NotAllowed;
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        if (await MemberLock.TakeAsync(session, cancellationToken) is null
            || await session.Configuration.Memberships.SingleOrDefaultAsync(item => item.PersonId == access.PersonId, cancellationToken) is not { } member)
        {
            return WorkspaceProblem.NotFound;
        }

        if (await IsLastOwnerAsync(session, member, cancellationToken))
        {
            return WorkspaceProblem.LastOwner;
        }

        session.Record(clock.GetUtcNow(), new(AuditAction.MemberLeft, access.PersonName, $"{member.Role}"));
        session.Configuration.Remove(member);
        await session.CommitAsync(cancellationToken);
        return WorkspaceProblem.None;
    }

    private static async Task<(Membership? Member, WorkspaceProblem Problem)> FindAsync(
        TenantSession session, Guid personId, WorkspaceRole? role, CancellationToken cancellationToken)
    {
        if (await MemberLock.TakeAsync(session, WorkspaceRight.ManageMembers, cancellationToken) is null)
        {
            return (null, WorkspaceProblem.NotAllowed);
        }

        if (await session.Configuration.Memberships.SingleOrDefaultAsync(item => item.PersonId == personId, cancellationToken) is not { } member)
        {
            return (null, WorkspaceProblem.NotFound);
        }

        if (!session.Access.Role.CanAssign(member.Role) || (role is { } wanted && !session.Access.Role.CanAssign(wanted)))
        {
            return (null, WorkspaceProblem.NotAllowed);
        }

        return role != WorkspaceRole.Owner && await IsLastOwnerAsync(session, member, cancellationToken)
            ? (null, WorkspaceProblem.LastOwner)
            : (member, WorkspaceProblem.None);
    }

    private static async Task<bool> IsLastOwnerAsync(TenantSession session, Membership member, CancellationToken cancellationToken) =>
        member.Role == WorkspaceRole.Owner
        && !await MemberLock.HasOtherOwnerAsync(session, member.PersonId, cancellationToken);

    private static Task<string> NameAsync(TenantSession session, Guid personId, CancellationToken cancellationToken) =>
        session.Configuration.People.Where(person => person.Id == personId).Select(static person => person.DisplayName).SingleAsync(cancellationToken);
}
