using Npgsql;
using Visibeam.Ingestion.Sites;
using Visibeam.Storage.Events;

namespace Visibeam.Storage.Sites;

internal sealed class PostgresSiteSource(CollectorDataSource database) : ISiteSource
{
    public async Task<IReadOnlyList<CollectedSite>> LoadAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.Source.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand("select id, workspace_id from sites where deleted_at is null", connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var sites = new List<CollectedSite>();
        while (await reader.ReadAsync(cancellationToken))
        {
            sites.Add(new(reader.GetGuid(0), reader.GetGuid(1)));
        }

        return sites;
    }
}
