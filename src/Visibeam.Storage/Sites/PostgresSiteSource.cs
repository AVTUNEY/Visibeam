using Npgsql;
using Visibeam.Domain.Sites;
using Visibeam.Ingestion.Sites;
using Visibeam.Storage.Events;

namespace Visibeam.Storage.Sites;

internal sealed class PostgresSiteSource(CollectorDataSource database) : ISiteSource
{
    public async Task<IReadOnlyList<CollectedSite>> LoadAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.Source.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand("select id, workspace_id, kind, slug, destination from sites where deleted_at is null", connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var sites = new List<CollectedSite>();
        while (await reader.ReadAsync(cancellationToken))
        {
            sites.Add(new(
                reader.GetGuid(0),
                reader.GetGuid(1),
                (SiteKind)reader.GetInt16(2),
                reader.IsDBNull(3) ? null : reader.GetString(3),
                reader.IsDBNull(4) ? null : reader.GetString(4)));
        }

        return sites;
    }
}
