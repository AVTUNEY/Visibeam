using Microsoft.EntityFrameworkCore;
using Visibeam.Storage.Accounts;
using Visibeam.Storage.Auditing;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Storage.Keys;

public sealed class KeyService(WebDataSource database, TimeProvider clock)
{
    public const int LongestName = 100;
    public const int MostKeys = 50;

    internal const string Prefix = "key_";

    private const int HintLength = 8;

    public async Task<IReadOnlyList<KeyRow>> ListAsync(Guid personId, CancellationToken cancellationToken)
    {
        await using var session = await OpenAsync(personId, cancellationToken);
        var keys = await session.Context.ApiKeys.AsNoTracking().OrderByDescending(static key => key.CreatedAt).ThenBy(static key => key.Id).ToListAsync(cancellationToken);
        var workspaces = await session.Context.ApiKeyWorkspaces
            .Join(session.Context.Workspaces, static item => item.WorkspaceId, static workspace => workspace.Id, static (item, workspace) => new { item.KeyId, workspace.Name })
            .OrderBy(static item => item.Name)
            .ToListAsync(cancellationToken);
        var names = workspaces.ToLookup(static item => item.KeyId, static item => item.Name);
        return [.. keys.Select(key => new KeyRow(key.Id, key.Name, key.Hint, key.MayChange, [.. names[key.Id]], key.CreatedAt, key.ExpiresAt, key.LastUsedAt))];
    }

    public async Task<KeyCreation> CreateAsync(Guid personId, KeyDraft draft, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var name = draft.Name.Trim();
        if (name.Length is 0 or > LongestName)
        {
            return new(null, KeyProblem.NameRequired);
        }

        if (draft.ExpiresAt <= now)
        {
            return new(null, KeyProblem.DayInThePast);
        }

        await using var session = await OpenAsync(personId, cancellationToken);
        var person = await session.Context.People.FromSql($"select * from people where id = {personId} and disabled_at is null for update").AsNoTracking().SingleAsync(cancellationToken);
        var workspaces = await session.Context.Workspaces.AsNoTracking().Where(workspace => draft.Workspaces.Contains(workspace.Id)).ToListAsync(cancellationToken);
        if (workspaces.Count == 0 || workspaces.Count != draft.Workspaces.Distinct().Count())
        {
            return new(null, KeyProblem.WorkspaceRequired);
        }

        if (await session.Context.ApiKeys.CountAsync(cancellationToken) >= MostKeys)
        {
            return new(null, KeyProblem.TooMany);
        }

        return new(await AddAsync(session, person, draft with { Name = name }, workspaces, now, cancellationToken), KeyProblem.None);
    }

    public async Task RevokeAsync(Guid personId, Guid keyId, CancellationToken cancellationToken)
    {
        await using var session = await OpenAsync(personId, cancellationToken);
        var name = await session.Context.ApiKeys.Where(key => key.Id == keyId).Select(static key => key.Name).SingleOrDefaultAsync(cancellationToken);
        if (name is null || await session.Context.ApiKeys.Where(key => key.Id == keyId).ExecuteDeleteAsync(cancellationToken) == 0)
        {
            return;
        }

        var person = await session.Context.People.Where(item => item.Id == personId).Select(static item => item.DisplayName).SingleAsync(cancellationToken);
        session.Record(clock.GetUtcNow(), new(personId, person), new(AuditAction.KeyRevoked, name));
        await session.CommitAsync(cancellationToken);
    }

    private static async Task<string> AddAsync(
        DatabaseSession session, Person person, KeyDraft draft, IReadOnlyList<Workspace> workspaces, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var secret = Prefix + AccessTokens.Create();
        var key = new ApiKey
        {
            Id = Guid.CreateVersion7(now),
            PersonId = person.Id,
            Name = draft.Name,
            KeyHash = AccessTokens.Hash(secret),
            Hint = secret[..HintLength],
            MayChange = draft.MayChange,
            CreatedAt = now,
            ExpiresAt = draft.ExpiresAt,
        };
        session.Context.Add(key);
        await session.Context.SaveChangesAsync(cancellationToken);
        session.Context.AddRange(workspaces.Select(workspace => new ApiKeyWorkspace { KeyId = key.Id, WorkspaceId = workspace.Id }));
        var names = string.Join(", ", workspaces.Select(static workspace => workspace.Name));
        session.Record(now, new(person.Id, person.DisplayName), new(AuditAction.KeyCreated, draft.Name, null, names));
        await session.CommitAsync(cancellationToken);
        return secret;
    }

    private async Task<DatabaseSession> OpenAsync(Guid personId, CancellationToken cancellationToken)
    {
        var session = await DatabaseSession.OpenAsync(database, cancellationToken);
        await session.SetScopeAsync(DatabaseScopes.Person, personId, cancellationToken);
        return session;
    }
}
