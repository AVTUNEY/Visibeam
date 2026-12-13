using Npgsql;
using Visibeam.Domain.Sites;
using Visibeam.Ingestion.Sites;
using Visibeam.Storage.Events;

namespace Visibeam.Storage.Sites;

internal sealed class PostgresSiteSource(CollectorDataSource database, TimeProvider clock) : ISiteSource
{
    private const string Sites = "select id, workspace_id, kind, slug, destination from sites where deleted_at is null";
    private const string Refused = "select workspaces_over_quota($1)";

    public async Task<IReadOnlyList<CollectedSite>> LoadAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        await using var connection = await database.Source.OpenConnectionAsync(cancellationToken);
        var refused = await RefusedAsync(connection, now, cancellationToken);
        var nextMonth = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero).AddMonths(1);
        await using var command = new NpgsqlCommand(Sites, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var sites = new List<CollectedSite>();
        while (await reader.ReadAsync(cancellationToken))
        {
            var workspaceId = reader.GetGuid(1);
            sites.Add(new(
                reader.GetGuid(0),
                workspaceId,
                (SiteKind)reader.GetInt16(2),
                reader.IsDBNull(3) ? null : reader.GetString(3),
                reader.IsDBNull(4) ? null : reader.GetString(4),
                refused.Contains(workspaceId) ? nextMonth : null));
        }

        return sites;
    }

    private static async Task<HashSet<Guid>> RefusedAsync(NpgsqlConnection connection, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(Refused, connection) { Parameters = { new() { Value = now.UtcDateTime } } };
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var refused = new HashSet<Guid>();
        while (await reader.ReadAsync(cancellationToken))
        {
            refused.Add(reader.GetGuid(0));
        }

        return refused;
    }
}
