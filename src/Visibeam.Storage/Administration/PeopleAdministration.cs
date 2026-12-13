using Microsoft.EntityFrameworkCore;
using Npgsql;
using Visibeam.Domain.Accounts;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.SecondFactors;
using Visibeam.Storage.Tenancy;
using Visibeam.Storage.Workspaces;

namespace Visibeam.Storage.Administration;

public sealed class PeopleAdministration(WebDataSource database, TenantSessions sessions, TimeProvider clock)
{
    private const string EmailIndex = "people_email";

    private readonly Administrators _administrators = new(database);
    private readonly Passwords _passwords = new();

    public async Task<IReadOnlyList<PersonRow>?> ListAsync(Guid actorId, CancellationToken cancellationToken)
    {
        if (await _administrators.OpenAsync(actorId, cancellationToken) is not { Session: var session })
        {
            return null;
        }

        await using (session)
        {
            return await session.Context.People
                .OrderBy(static person => person.DisplayName).ThenBy(static person => person.Id)
                .Select(person => new PersonRow(
                    person.Id,
                    person.DisplayName,
                    person.Email,
                    person.Role,
                    person.DisabledAt != null,
                    person.CreatedAt,
                    session.Context.SignInSessions.Where(item => item.PersonId == person.Id).Max(static item => (DateTimeOffset?)item.LastSeenAt),
                    session.Context.SecondFactors.Any(factor => factor.PersonId == person.Id && factor.ConfirmedAt != null),
                    person.RequiresSecondFactor))
                .ToListAsync(cancellationToken);
        }
    }

    public async Task<PersonCreation> CreateAsync(Guid actorId, string name, string email, InstallationRole role, CancellationToken cancellationToken)
    {
        if (await _administrators.OpenAsync(actorId, cancellationToken) is not { Session: var session, Administrator: var actor } || !Enum.IsDefined(role))
        {
            return new(null, AdministrationProblem.NotAllowed);
        }

        await using (session)
        {
            if (name.Trim().Length is 0 or > AccountService.LongestName)
            {
                return new(null, AdministrationProblem.NameRequired);
            }

            if (EmailAddress.Normalize(email) is not { } address)
            {
                return new(null, AdministrationProblem.InvalidEmail);
            }

            return await AddAsync(session, actor, name.Trim(), address, role, cancellationToken);
        }
    }

    public async Task<PersonCreation> CreatePasswordLinkAsync(Guid actorId, Guid personId, CancellationToken cancellationToken)
    {
        string? token = null;
        var problem = await ChangeAsync(
            actorId,
            personId,
            (session, person, now) =>
            {
                token = PasswordLinks.Add(session, person.Id, now, PasswordLinks.InvitationLifetime);
                return Task.FromResult<(AuditFact?, AdministrationProblem)>((new(AuditAction.PasswordLinkCreated, person.DisplayName), AdministrationProblem.None));
            },
            cancellationToken);
        return new(problem == AdministrationProblem.None ? token : null, problem);
    }

    public Task<AdministrationProblem> ChangeRoleAsync(Guid actorId, Guid personId, InstallationRole role, CancellationToken cancellationToken) =>
        ChangeAsync(
            actorId,
            personId,
            async (session, person, _) =>
            {
                if (!Enum.IsDefined(role))
                {
                    return (null, AdministrationProblem.NotAllowed);
                }

                if (role != InstallationRole.Administrator && await IsLastAdministratorAsync(session, person, cancellationToken))
                {
                    return (null, AdministrationProblem.LastAdministrator);
                }

                if (role == InstallationRole.ViewOnly && person.Role != role && await LeavesOthersWithoutOwnerAsync(person.Id, cancellationToken))
                {
                    return (null, AdministrationProblem.OwnsWorkspaces);
                }

                var earlier = person.Role;
                person.Role = role;
                return (earlier == role ? null : new(AuditAction.InstallationRoleChanged, person.DisplayName, $"{earlier}", $"{role}"), AdministrationProblem.None);
            },
            cancellationToken);

    public Task<AdministrationProblem> DisableAsync(Guid actorId, Guid personId, CancellationToken cancellationToken) =>
        ChangeAsync(
            actorId,
            personId,
            async (session, person, now) =>
            {
                if (person.Id == actorId)
                {
                    return (null, AdministrationProblem.OwnAccount);
                }

                if (person.DisabledAt is null && await LeavesOthersWithoutOwnerAsync(person.Id, cancellationToken))
                {
                    return (null, AdministrationProblem.OwnsWorkspaces);
                }

                person.DisabledAt ??= now;
                await SignInGate.EndAllAsync(session, person.Id, null, cancellationToken);
                await session.Context.PasswordLinks.Where(link => link.PersonId == person.Id).ExecuteDeleteAsync(cancellationToken);
                return (new(AuditAction.PersonDisabled, person.DisplayName), AdministrationProblem.None);
            },
            cancellationToken);

    public Task<AdministrationProblem> EnableAsync(Guid actorId, Guid personId, CancellationToken cancellationToken) =>
        ChangeAsync(
            actorId,
            personId,
            static (_, person, _) =>
            {
                person.DisabledAt = null;
                return Task.FromResult<(AuditFact?, AdministrationProblem)>((new(AuditAction.PersonEnabled, person.DisplayName), AdministrationProblem.None));
            },
            cancellationToken);

    public Task<AdministrationProblem> RequireSecondFactorAsync(Guid actorId, Guid personId, bool isRequired, CancellationToken cancellationToken) =>
        ChangeAsync(
            actorId,
            personId,
            (_, person, _) =>
            {
                var isNew = person.RequiresSecondFactor != isRequired;
                person.RequiresSecondFactor = isRequired;
                return Task.FromResult<(AuditFact?, AdministrationProblem)>((isNew ? RequirementFact(isRequired, person.DisplayName) : null, AdministrationProblem.None));
            },
            cancellationToken);

    public Task<AdministrationProblem> ResetSecondFactorAsync(Guid actorId, Guid personId, CancellationToken cancellationToken) =>
        ChangeAsync(
            actorId,
            personId,
            async (session, person, _) =>
            {
                if (person.Id == actorId)
                {
                    return (null, AdministrationProblem.OwnAccount);
                }

                await SecondFactorService.RemoveAsync(session, person, true, cancellationToken);
                return (new(AuditAction.SecondFactorReset, person.DisplayName), AdministrationProblem.None);
            },
            cancellationToken);

    public async Task<AdministrationProblem> DeleteAsync(Guid actorId, Guid personId, string typedEmail, CancellationToken cancellationToken)
    {
        var isOnlyOwner = await IsOnlyOwnerAsync(personId, cancellationToken);
        return await ChangeAsync(
            actorId,
            personId,
            (session, person, _) =>
            {
                var problem = person.Id == actorId ? AdministrationProblem.OwnAccount
                    : EmailAddress.Normalize(typedEmail) != person.Email ? AdministrationProblem.NameDoesNotMatch
                    : isOnlyOwner ? AdministrationProblem.OwnsWorkspaces
                    : AdministrationProblem.None;
                if (problem == AdministrationProblem.None)
                {
                    session.Context.Remove(person);
                }

                return Task.FromResult<(AuditFact?, AdministrationProblem)>((new(AuditAction.PersonDeleted, person.DisplayName), problem));
            },
            cancellationToken);
    }

    internal static AuditFact RequirementFact(bool isRequired, string? subject = null) =>
        new(isRequired ? AuditAction.SecondFactorRequired : AuditAction.SecondFactorNoLongerRequired, subject);

    private static async Task<bool> IsLastAdministratorAsync(DatabaseSession session, Person person, CancellationToken cancellationToken) =>
        person.Role == InstallationRole.Administrator
        && !await session.Context.People.AnyAsync(
            item => item.Id != person.Id && item.Role == InstallationRole.Administrator && item.DisabledAt == null, cancellationToken);

    private async Task<PersonCreation> AddAsync(
        DatabaseSession session, Person actor, string name, string email, InstallationRole role, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var person = new Person
        {
            Id = Guid.CreateVersion7(now),
            Email = email,
            DisplayName = name,
            PasswordHash = _passwords.HashOfNothing(),
            HasPassword = false,
            Role = role,
            CreatedAt = now,
        };
        session.Context.Add(person);
        try
        {
            await session.Context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { ConstraintName: EmailIndex })
        {
            return new(null, AdministrationProblem.EmailTaken);
        }

        var token = PasswordLinks.Add(session, person.Id, now, PasswordLinks.InvitationLifetime);
        session.Record(now, new(actor.Id, actor.DisplayName), new(AuditAction.PersonCreated, person.DisplayName, null, $"{role}"));
        await session.CommitAsync(cancellationToken);
        return new(token, AdministrationProblem.None);
    }

    private async Task<AdministrationProblem> ChangeAsync(
        Guid actorId,
        Guid personId,
        Func<DatabaseSession, Person, DateTimeOffset, Task<(AuditFact? Fact, AdministrationProblem Problem)>> change,
        CancellationToken cancellationToken)
    {
        if (await _administrators.OpenAsync(actorId, cancellationToken) is not { Session: var session, Administrator: var actor })
        {
            return AdministrationProblem.NotAllowed;
        }

        await using (session)
        {
            if (await session.Context.People.SingleOrDefaultAsync(item => item.Id == personId, cancellationToken) is not { } person)
            {
                return AdministrationProblem.NotFound;
            }

            var now = clock.GetUtcNow();
            var (fact, problem) = await change(session, person, now);
            if (problem != AdministrationProblem.None)
            {
                return problem;
            }

            if (fact is not null)
            {
                session.Record(now, new(actor.Id, actor.DisplayName), fact);
                await TellWorkspacesAsync(session, person, now, new(actor.Id, actor.DisplayName), fact, cancellationToken);
            }

            await session.CommitAsync(cancellationToken);
            return AdministrationProblem.None;
        }
    }

    private static async Task TellWorkspacesAsync(
        DatabaseSession session, Person person, DateTimeOffset now, AuditActor actor, AuditFact fact, CancellationToken cancellationToken)
    {
        if (fact.Action != AuditAction.PasswordLinkCreated)
        {
            return;
        }

        await session.SetScopeAsync(DatabaseScopes.Person, person.Id, cancellationToken);
        var workspaces = await session.Context.Memberships.AsNoTracking()
            .Where(membership => membership.PersonId == person.Id).Select(static membership => membership.WorkspaceId).ToListAsync(cancellationToken);
        foreach (var workspaceId in workspaces)
        {
            await session.WriteInAsync(workspaceId, context => context.Add(AuditWriter.Entry(workspaceId, now, actor, fact)), cancellationToken);
        }

        await session.EnterScopeAsync(null, cancellationToken);
    }

    private Task<bool> IsOnlyOwnerAsync(Guid personId, CancellationToken cancellationToken) =>
        OwnsAsync(personId, async session => !await MemberLock.HasOtherOwnerAsync(session, personId, cancellationToken), cancellationToken);

    private Task<bool> LeavesOthersWithoutOwnerAsync(Guid personId, CancellationToken cancellationToken) =>
        OwnsAsync(
            personId,
            async session => await session.Configuration.Memberships.AnyAsync(member => member.PersonId != personId, cancellationToken)
                && !await MemberLock.HasOtherOwnerAsync(session, personId, cancellationToken),
            cancellationToken);

    private async Task<bool> OwnsAsync(Guid personId, Func<TenantSession, Task<bool>> matters, CancellationToken cancellationToken)
    {
        List<Guid> owned;
        await using (var session = await DatabaseSession.OpenAsync(database, cancellationToken))
        {
            await session.SetScopeAsync(DatabaseScopes.Person, personId, cancellationToken);
            owned = await session.Context.Memberships
                .Where(membership => membership.PersonId == personId && membership.Role == WorkspaceRole.Owner)
                .Select(static membership => membership.WorkspaceId)
                .ToListAsync(cancellationToken);
        }

        foreach (var workspaceId in owned)
        {
            await using var session = await sessions.OpenAsync(new(workspaceId, "", "", WorkspaceRole.Owner), cancellationToken);
            if (await matters(session))
            {
                return true;
            }
        }

        return false;
    }
}
