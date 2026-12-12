using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Activity;

public static class SiteActivityQuery
{
    private static readonly TimeSpan _activeWindow = TimeSpan.FromMinutes(5);

    public static async Task<SiteActivity> RunAsync(TenantSession session, Guid siteId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var command = session.Command(
            """
            select
                (select min(occurred_at) from events where site_id = $1),
                (select max(occurred_at) from events where site_id = $1),
                (select count(distinct session_id) from events where site_id = $1 and occurred_at >= $2 and occurred_at <= $3)
            """);
        command.Parameters.Add(new() { Value = siteId });
        command.Parameters.Add(new() { Value = (now - _activeWindow).UtcDateTime });
        command.Parameters.Add(new() { Value = now.UtcDateTime });
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return new(Moment(reader, 0), Moment(reader, 1), reader.GetInt64(2));
    }

    private static DateTimeOffset? Moment(Npgsql.NpgsqlDataReader reader, int column) =>
        reader.IsDBNull(column) ? null : reader.GetFieldValue<DateTimeOffset>(column);
}
