using Npgsql;
using Visibeam.Ingestion.Events;

namespace Visibeam.Storage.Events;

internal static class SessionTable
{
    private const string Upsert =
        """
        insert into sessions (
            id, workspace_id, site_id, distinct_id, browser, operating_system, device, screen, language, country, region, city,
            first_seen_at, last_seen_at)
        select * from unnest(
            $1::uuid[], $2::uuid[], $3::uuid[], $4::text[], $5::text[], $6::text[], $7::text[], $8::text[], $9::text[], $10::text[],
            $11::text[], $12::text[], $13::timestamptz[], $14::timestamptz[]) as batch (
            id, workspace_id, site_id, distinct_id, browser, operating_system, device, screen, language, country, region, city,
            first_seen_at, last_seen_at)
        order by site_id, id
        on conflict (site_id, id) do update set
            first_seen_at = least(sessions.first_seen_at, excluded.first_seen_at),
            last_seen_at = greatest(sessions.last_seen_at, excluded.last_seen_at)
        returning site_id, id, distinct_id, browser, operating_system, device, screen, language, country, region, city
        """;

    private const string Claim =
        """
        update sessions set distinct_id = claim.distinct_id
        from unnest($1::uuid[], $2::uuid[], $3::text[]) as claim (site_id, id, distinct_id)
        where sessions.site_id = claim.site_id and sessions.id = claim.id
        """;

    public static async Task<Dictionary<(Guid SiteId, Guid Id), SessionState>> LockAsync(WriteScope scope, IReadOnlyCollection<SessionSeed> seeds)
    {
        var sessions = seeds.ToDictionary(static seed => (seed.SiteId, seed.Id), static seed => new SessionState(seed));
        await using var command = scope.Command(
            Upsert,
            seeds.Select(static seed => seed.Id).ToArray(),
            seeds.Select(static seed => seed.WorkspaceId).ToArray(),
            seeds.Select(static seed => seed.SiteId).ToArray(),
            seeds.Select(static seed => seed.DistinctId).ToArray(),
            Visitor(seeds, static visitor => visitor.Browser),
            Visitor(seeds, static visitor => visitor.OperatingSystem),
            Visitor(seeds, static visitor => visitor.Device),
            Visitor(seeds, static visitor => visitor.Screen),
            Visitor(seeds, static visitor => visitor.Language),
            Visitor(seeds, static visitor => visitor.Country),
            Visitor(seeds, static visitor => visitor.Region),
            Visitor(seeds, static visitor => visitor.City),
            seeds.Select(static seed => seed.FirstSeenAt.UtcDateTime).ToArray(),
            seeds.Select(static seed => seed.LastSeenAt.UtcDateTime).ToArray());
        await using var reader = await command.ExecuteReaderAsync(scope.CancellationToken);
        while (await reader.ReadAsync(scope.CancellationToken))
        {
            sessions[(reader.GetGuid(0), reader.GetGuid(1))].Restore(Text(reader, 2), ReadVisitor(reader));
        }

        return sessions;
    }

    public static async Task SaveClaimsAsync(WriteScope scope, IEnumerable<SessionState> sessions)
    {
        var claimed = sessions.Where(static session => session.IsClaimed).ToArray();
        if (claimed.Length > 0)
        {
            await scope.ExecuteAsync(
                Claim,
                claimed.Select(static session => session.SiteId).ToArray(),
                claimed.Select(static session => session.Id).ToArray(),
                claimed.Select(static session => session.DistinctId).ToArray());
        }
    }

    private static string?[] Visitor(IReadOnlyCollection<SessionSeed> seeds, Func<VisitorDetails, string?> field) =>
        [.. seeds.Select(seed => field(seed.Visitor))];

    private static VisitorDetails ReadVisitor(NpgsqlDataReader reader) => new()
    {
        Browser = Text(reader, 3),
        OperatingSystem = Text(reader, 4),
        Device = Text(reader, 5),
        Screen = Text(reader, 6),
        Language = Text(reader, 7),
        Country = Text(reader, 8),
        Region = Text(reader, 9),
        City = Text(reader, 10),
    };

    private static string? Text(NpgsqlDataReader reader, int column) => reader.IsDBNull(column) ? null : reader.GetString(column);
}
