using Microsoft.EntityFrameworkCore;
using Npgsql;
using Visibeam.Domain.Accounts;
using Visibeam.Domain.Workspaces;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Erasing;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Workspaces;

public sealed class WorkspaceService(WebDataSource database, TenantSessions sessions, WorkSignal<SiteErasure> erasures, TimeProvider clock)
{
    public const int LongestName = 100;

    private const string SlugIndex = "workspaces_slug_key";
    private const int MostAttempts = 5;
    private const int SuffixLength = 5;

    public async Task<bool> MayCreateAsync(Guid personId, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        return await FindCreatorAsync(session, personId, cancellationToken) is not null;
    }

    public async Task<WorkspaceChange> CreateAsync(Guid personId, string name, CancellationToken cancellationToken)
    {
        if (!IsName(name))
        {
            return new(null, WorkspaceProblem.NameRequired);
        }

        var slug = WorkspaceSlug.From(name);
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await CreateAsync(personId, name.Trim(), attempt == 1 ? slug : $"{slug}-{Suffix()}", cancellationToken);
            }
            catch (DbUpdateException exception) when (attempt < MostAttempts && exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: SlugIndex,
            })
            {
                continue;
            }
        }
    }

    public async Task<WorkspaceProblem> RenameAsync(WorkspaceAccess access, string name, CancellationToken cancellationToken)
    {
        if (!IsName(name))
        {
            return WorkspaceProblem.NameRequired;
        }

        await using var session = await sessions.OpenAsync(access, cancellationToken);
        if (await MemberLock.TakeAsync(session, WorkspaceRight.ManageMembers, cancellationToken) is not { } workspace)
        {
            return WorkspaceProblem.NotAllowed;
        }

        var earlier = workspace.Name;
        workspace.Name = name.Trim();
        session.Record(clock.GetUtcNow(), new(AuditAction.WorkspaceRenamed, null, earlier, workspace.Name));
        await session.CommitAsync(cancellationToken);
        return WorkspaceProblem.None;
    }

    public async Task<bool> RequiresSecondFactorAsync(WorkspaceAccess access, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        return await session.Configuration.Workspaces.AnyAsync(static workspace => workspace.RequiresSecondFactor, cancellationToken);
    }

    public async Task<WorkspaceProblem> RequireSecondFactorAsync(WorkspaceAccess access, bool isRequired, CancellationToken cancellationToken)
    {
        await using var session = await sessions.OpenAsync(access, cancellationToken);
        if (await MemberLock.TakeAsync(session, WorkspaceRight.RequireSecondFactor, cancellationToken) is not { } workspace)
        {
            return WorkspaceProblem.NotAllowed;
        }

        if (workspace.RequiresSecondFactor != isRequired)
        {
            workspace.RequiresSecondFactor = isRequired;
            session.Record(clock.GetUtcNow(), new(isRequired ? AuditAction.SecondFactorRequired : AuditAction.SecondFactorNoLongerRequired));
            await session.CommitAsync(cancellationToken);
        }

        return WorkspaceProblem.None;
    }

    public async Task<WorkspaceProblem> DeleteAsync(WorkspaceAccess access, string typedName, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        string name;
        await using (var session = await sessions.OpenAsync(access, cancellationToken))
        {
            if (await MemberLock.TakeAsync(session, WorkspaceRight.DeleteWorkspace, cancellationToken) is not { } workspace)
            {
                return WorkspaceProblem.NotAllowed;
            }

            name = workspace.Name;
            if (typedName.Trim() != name)
            {
                return WorkspaceProblem.NameDoesNotMatch;
            }

            await WorkspaceRemoval.MarkAsync(session, workspace, now, cancellationToken);
            await session.CommitAsync(cancellationToken);
        }

        erasures.Wake();
        await using var installation = await DatabaseSession.OpenAsync(database, cancellationToken);
        installation.Record(now, new(access.PersonId, access.PersonName), new(AuditAction.WorkspaceDeleted, name));
        await installation.CommitAsync(cancellationToken);
        return WorkspaceProblem.None;
    }

    private static string Suffix() => Accounts.AccessTokens.CreateCode()[..SuffixLength].ToLowerInvariant();

    private static bool IsName(string name) => name.Trim().Length is > 0 and <= LongestName;

    private static async Task<Person?> FindCreatorAsync(DatabaseSession session, Guid personId, CancellationToken cancellationToken)
    {
        var person = await session.Context.People.AsNoTracking().SingleOrDefaultAsync(item => item.Id == personId && item.DisabledAt == null, cancellationToken);
        var rule = await session.Context.Installations.Select(static installation => installation.WorkspaceCreation).SingleAsync(cancellationToken);
        return person?.Role == InstallationRole.Administrator || (person?.Role == InstallationRole.Standard && rule == WorkspaceCreation.Everyone) ? person : null;
    }

    private async Task<WorkspaceChange> CreateAsync(Guid personId, string name, string slug, CancellationToken cancellationToken)
    {
        await using var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        if (await FindCreatorAsync(session, personId, cancellationToken) is not { } person)
        {
            return new(null, WorkspaceProblem.NotAllowed);
        }

        var now = clock.GetUtcNow();
        var workspace = new Workspace { Id = Guid.CreateVersion7(now), Name = name, Slug = slug, CreatedAt = now };
        await session.SetScopeAsync(DatabaseScopes.Workspace, workspace.Id, cancellationToken);
        session.Context.Add(workspace);
        await session.Context.SaveChangesAsync(cancellationToken);
        session.Context.Add(new Membership { WorkspaceId = workspace.Id, PersonId = person.Id, Role = WorkspaceRole.Owner, CreatedAt = now });
        session.Context.Add(AuditWriter.Entry(workspace.Id, now, new(person.Id, person.DisplayName), new(AuditAction.WorkspaceCreated, name)));
        await session.CommitAsync(cancellationToken);
        return new(slug, WorkspaceProblem.None);
    }
}
