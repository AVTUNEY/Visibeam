using Microsoft.EntityFrameworkCore;
using Npgsql;
using Visibeam.Domain.Accounts;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Plans;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Workspaces;

public sealed class InvitationService(WebDataSource database, TenantSessions sessions, TimeProvider clock)
{
    public async Task<IReadOnlyList<InvitationRow>> ListAsync(WorkspaceAccess access, CancellationToken cancellationToken)
    {
        if (!access.Allows(WorkspaceRight.ManageMembers))
        {
            return [];
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        return await Valid(session, clock.GetUtcNow())
            .Join(
                session.Configuration.People,
                static invitation => invitation.CreatedBy,
                static person => person.Id,
                static (invitation, person) => new { invitation, person.DisplayName })
            .OrderByDescending(static row => row.invitation.CreatedAt).ThenBy(static row => row.invitation.Id)
            .Select(static row => new InvitationRow(row.invitation.Id, row.invitation.Role, row.DisplayName, row.invitation.CreatedAt, row.invitation.ExpiresAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<InvitationCode> CreateAsync(WorkspaceAccess access, WorkspaceRole role, InvitationLifetime lifetime, CancellationToken cancellationToken)
    {
        if (access.PersonId is not { } personId || !Enum.IsDefined(role) || role == WorkspaceRole.Owner || !Enum.IsDefined(lifetime))
        {
            return new(null, WorkspaceProblem.NotAllowed);
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        if (await MemberLock.TakeAsync(session, WorkspaceRight.ManageMembers, cancellationToken) is null)
        {
            return new(null, WorkspaceProblem.NotAllowed);
        }

        var now = clock.GetUtcNow();
        if (await CheckPlanAsync(session, now, cancellationToken) is var limit and not WorkspaceProblem.None)
        {
            return new(null, limit);
        }

        var code = AccessTokens.CreateCode();
        session.Configuration.Add(new Invitation
        {
            Id = Guid.CreateVersion7(now),
            WorkspaceId = access.WorkspaceId,
            CodeHash = AccessTokens.HashCode(code),
            Role = role,
            CreatedBy = personId,
            CreatedAt = now,
            ExpiresAt = lifetime == InvitationLifetime.Unlimited ? null : now.AddDays((int)lifetime),
        });
        session.Record(now, new(AuditAction.InvitationCreated, null, null, $"{role}"));
        await session.CommitAsync(cancellationToken);
        return new(code, WorkspaceProblem.None);
    }

    public async Task<WorkspaceProblem> RevokeAsync(WorkspaceAccess access, Guid invitationId, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        if (await MemberLock.TakeAsync(session, WorkspaceRight.ManageMembers, cancellationToken) is null)
        {
            return WorkspaceProblem.NotAllowed;
        }

        if (await session.Configuration.Invitations.SingleOrDefaultAsync(item => item.Id == invitationId, cancellationToken) is not { } invitation)
        {
            return WorkspaceProblem.NotFound;
        }

        session.Configuration.Remove(invitation);
        session.Record(clock.GetUtcNow(), new(AuditAction.InvitationRevoked, null, $"{invitation.Role}"));
        await session.CommitAsync(cancellationToken);
        return WorkspaceProblem.None;
    }

    public async Task<InvitationOffer?> FindAsync(string code, CancellationToken cancellationToken)
    {
        if (await OpenAsync(code, cancellationToken) is not { } session)
        {
            return null;
        }

        await using (session)
        {
            var role = await RoleAsync(session, code, cancellationToken);
            var name = await session.Configuration.Workspaces.Select(static workspace => workspace.Name).SingleOrDefaultAsync(cancellationToken);
            return role is { } offered && name is not null ? new(name, offered) : null;
        }
    }

    public async Task<WorkspaceChange> AcceptAsync(Guid personId, string code, CancellationToken cancellationToken)
    {
        if (await NameAsync(personId, cancellationToken) is not { } name || await OpenAsync(code, cancellationToken) is not { } session)
        {
            return new(null, WorkspaceProblem.InvitationNotValid);
        }

        await using (session)
        {
            if (await MemberLock.TakeAsync(session, cancellationToken) is not { } workspace || await RoleAsync(session, code, cancellationToken) is not { } role)
            {
                return new(null, WorkspaceProblem.InvitationNotValid);
            }

            if (await IsRefusedAsync(session, personId, code, cancellationToken))
            {
                return new(null, WorkspaceProblem.InvitationNotValid);
            }

            if (await session.Configuration.Memberships.AnyAsync(item => item.PersonId == personId, cancellationToken))
            {
                return new(workspace.Slug, WorkspaceProblem.AlreadyMember);
            }

            var now = clock.GetUtcNow();
            if (await CheckPlanAsync(session, now, cancellationToken) is var limit and not WorkspaceProblem.None)
            {
                return new(null, limit);
            }

            session.Configuration.Add(new Membership { WorkspaceId = workspace.Id, PersonId = personId, Role = role, CreatedAt = now });
            session.Record(now, new(personId, name), new(AuditAction.MemberJoined, name, null, $"{role}"));
            await session.CommitAsync(cancellationToken);
            return new(workspace.Slug, WorkspaceProblem.None);
        }
    }

    private static async Task<WorkspaceProblem> CheckPlanAsync(TenantSession session, DateTimeOffset now, CancellationToken cancellationToken) =>
        await PlanLimits.CheckMemberAsync(session, now, cancellationToken) switch
        {
            PlanProblem.None => WorkspaceProblem.None,
            PlanProblem.PaymentOverdue => WorkspaceProblem.PaymentOverdue,
            _ => WorkspaceProblem.PlanLimitReached,
        };

    private static async Task<bool> IsRefusedAsync(TenantSession session, Guid personId, string code, CancellationToken cancellationToken)
    {
        var hash = AccessTokens.HashCode(code);
        return await session.Configuration.Invitations.AnyAsync(
            invitation => invitation.CodeHash == hash
                && session.Configuration.RefusedInvitations.Any(refused => refused.InvitationId == invitation.Id && refused.PersonId == personId),
            cancellationToken);
    }

    private static IQueryable<Invitation> Valid(TenantSession session, DateTimeOffset now) =>
        session.Configuration.Invitations.Where(invitation =>
            (invitation.ExpiresAt == null || invitation.ExpiresAt > now)
            && session.Configuration.Memberships.Any(member => member.PersonId == invitation.CreatedBy && member.Role >= WorkspaceRole.Manager)
            && session.Configuration.People.Any(person =>
                person.Id == invitation.CreatedBy && person.DisabledAt == null && person.Role != InstallationRole.ViewOnly));

    private async Task<WorkspaceRole?> RoleAsync(TenantSession session, string code, CancellationToken cancellationToken)
    {
        var hash = AccessTokens.HashCode(code);
        return await Valid(session, clock.GetUtcNow())
            .Where(invitation => invitation.CodeHash == hash)
            .Select(static invitation => (WorkspaceRole?)invitation.Role)
            .SingleOrDefaultAsync(cancellationToken);
    }

    private async Task<TenantSession?> OpenAsync(string code, CancellationToken cancellationToken)
    {
        await using var command = database.Source.CreateCommand("select find_invitation($1)");
        command.Parameters.Add(new NpgsqlParameter { Value = AccessTokens.HashCode(code) });
        return await command.ExecuteScalarAsync(cancellationToken) is Guid workspaceId
            ? await sessions.OpenAsync(new(workspaceId, "", "", WorkspaceRole.Viewer), cancellationToken)
            : null;
    }

    private async Task<string?> NameAsync(Guid personId, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        return await session.Context.People.Where(person => person.Id == personId && person.DisabledAt == null)
            .Select(static person => person.DisplayName)
            .SingleOrDefaultAsync(cancellationToken);
    }
}
