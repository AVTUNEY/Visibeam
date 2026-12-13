using Npgsql;
using Visibeam.Domain.Recording;
using Visibeam.Domain.Sites;
using Visibeam.Ingestion.Sites;
using Visibeam.Storage.Events;

namespace Visibeam.Storage.Sites;

internal sealed class PostgresSiteSource(CollectorDataSource database, TimeProvider clock) : ISiteSource
{
    private const int RecorderColumn = 5;

    private const string Refused = "select workspaces_over_quota($1)";

    private const string Select =
        """
        select sites.id, sites.workspace_id, sites.kind, sites.slug, sites.destination,
            recorder.replay, recorder.heatmap, recorder.replay_rate, recorder.heatmap_rate, recorder.masking,
            recorder.longest_seconds, recorder.left_out, recorder.keep_days
        from sites
        left join site_recorders as recorder on recorder.site_id = sites.id and (recorder.replay or recorder.heatmap)
        where sites.deleted_at is null
        """;

    public async Task<IReadOnlyList<CollectedSite>> LoadAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        await using var connection = await database.Source.OpenConnectionAsync(cancellationToken);
        var refused = await RefusedAsync(connection, now, cancellationToken);
        var nextMonth = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero).AddMonths(1);
        await using var command = new NpgsqlCommand(Select, connection);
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
                reader.IsDBNull(4) ? null : reader.GetString(4))
            {
                RefusedUntil = refused.Contains(workspaceId) ? nextMonth : null,
                Recorder = reader.IsDBNull(RecorderColumn) || refused.Contains(workspaceId) ? null : Recorder(reader),
            });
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

    private static RecorderSettings Recorder(NpgsqlDataReader reader) => new()
    {
        Replay = reader.GetBoolean(RecorderColumn),
        Heatmap = reader.GetBoolean(RecorderColumn + 1),
        ReplayRate = reader.GetInt16(RecorderColumn + 2),
        HeatmapRate = reader.GetInt16(RecorderColumn + 3),
        Masking = (MaskingLevel)reader.GetInt16(RecorderColumn + 4),
        LongestSeconds = reader.GetInt32(RecorderColumn + 5),
        LeftOut = reader.GetString(RecorderColumn + 6),
        KeepDays = reader.GetInt16(RecorderColumn + 7),
    };
}
