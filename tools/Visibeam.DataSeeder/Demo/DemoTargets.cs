using Npgsql;

namespace Visibeam.DataSeeder.Demo;

internal sealed class DemoTargets(TimeProvider clock)
{
    private const char Assignment = '=';

    public static async Task<IReadOnlyList<DemoTarget>> ByIdAsync(string sites, NpgsqlDataSource collector, CancellationToken cancellationToken)
    {
        var targets = new List<DemoTarget>();
        foreach (var entry in sites.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var key = entry[..Math.Max(0, entry.IndexOf(Assignment, StringComparison.Ordinal))];
            var site = DemoSites.All.FirstOrDefault(site => site.Key == key) ?? throw new SeederException($"'{entry}' is not one of shop=<id>, product=<id>, magazine=<id>.");
            var id = Guid.TryParse(entry[(key.Length + 1)..], out var parsed) ? parsed : throw new SeederException($"'{entry}' has no valid site id.");
            await using var command = collector.CreateCommand("select workspace_id from sites where id = $1");
            command.Parameters.Add(new() { Value = id });
            var workspace = await command.ExecuteScalarAsync(cancellationToken) ?? throw new SeederException($"There is no site {id}.");
            targets.Add(new(site, id, (Guid)workspace));
        }

        return targets;
    }

    public async Task<IReadOnlyList<DemoTarget>> ByWorkspaceAsync(string workspace, bool create, NpgsqlDataSource owner, CancellationToken cancellationToken)
    {
        var workspaceId = await FindAsync(owner, "select id from workspaces where name = $1 or slug = $1", cancellationToken, workspace)
            ?? (create ? await CreateWorkspaceAsync(owner, workspace, cancellationToken) : throw new SeederException($"There is no workspace '{workspace}'. Add --create true to create it."));
        var targets = new List<DemoTarget>();
        foreach (var site in DemoSites.All)
        {
            var siteId = await FindAsync(owner, "select id from sites where workspace_id = $1 and kind = 0 and (name = $2 or domain = $3)", cancellationToken, workspaceId, site.Name, site.Domain)
                ?? (create ? await CreateSiteAsync(owner, workspaceId, site, cancellationToken) : throw new SeederException($"The workspace has no site '{site.Name}'. Add --create true to create it."));
            targets.Add(new(site, siteId, workspaceId));
        }

        return targets;
    }

    private async Task<Guid> CreateWorkspaceAsync(NpgsqlDataSource owner, string name, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var id = Guid.CreateVersion7(now);
        await using var command = Command(
            owner, "insert into workspaces (id, name, slug, created_at) values ($1, $2, $3, $4)", id, name, Domain.Workspaces.WorkspaceSlug.From(name), now.UtcDateTime);
        await command.ExecuteNonQueryAsync(cancellationToken);
        return id;
    }

    private async Task<Guid> CreateSiteAsync(NpgsqlDataSource owner, Guid workspaceId, DemoSite site, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var id = Guid.CreateVersion7(now);
        await using var command = Command(
            owner, "insert into sites (id, workspace_id, name, domain, created_at) values ($1, $2, $3, $4, $5)", id, workspaceId, site.Name, site.Domain, now.UtcDateTime);
        await command.ExecuteNonQueryAsync(cancellationToken);
        return id;
    }

    private static async Task<Guid?> FindAsync(NpgsqlDataSource owner, string sql, CancellationToken cancellationToken, params object[] values)
    {
        await using var command = Command(owner, sql, values);
        return (Guid?)await command.ExecuteScalarAsync(cancellationToken);
    }

    private static NpgsqlCommand Command(NpgsqlDataSource owner, string sql, params object[] values)
    {
        var command = owner.CreateCommand(sql);
        foreach (var value in values)
        {
            command.Parameters.Add(new() { Value = value });
        }

        return command;
    }
}
