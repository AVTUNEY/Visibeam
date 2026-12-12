using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Sites;

public static class SiteTrendQuery
{
    private const int HalvesPerDay = 2;
    private const int HoursPerHalf = 12;

    public static async Task<Dictionary<Guid, SiteTrend>> RunAsync(
        TenantSession session, IReadOnlyCollection<Guid> sites, DateRange range, string timeZone, CancellationToken cancellationToken)
    {
        var count = await CountHalvesAsync(session, range, timeZone, cancellationToken);
        var visitors = sites.ToDictionary(static site => site, static _ => 0L);
        var halves = sites.ToDictionary(static site => site, _ => new long[count]);
        await using var command = session.Command(
            $"""
            select site_id, half, count(distinct session_id)
            from (
                select events.site_id, events.session_id,
                    (moment.at::date - ($2 at time zone $4)::date) * {HalvesPerDay} + extract(hour from moment.at)::integer / {HoursPerHalf} as half
                from events cross join lateral (select events.occurred_at at time zone $4 as at) as moment
                where events.site_id = any($1) and events.occurred_at >= $2 and events.occurred_at < $3 and events.kind <> {ReportSql.CustomEvent}
            ) as seen
            group by grouping sets ((site_id, half), (site_id))
            """);
        command.Parameters.Add(new() { Value = sites.ToArray() });
        command.Parameters.Add(new() { Value = range.From.UtcDateTime });
        command.Parameters.Add(new() { Value = range.Until.UtcDateTime });
        command.Parameters.Add(new() { Value = timeZone });
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var site = reader.GetGuid(0);
            if (reader.IsDBNull(1))
            {
                visitors[site] = reader.GetInt64(2);
            }
            else
            {
                halves[site][reader.GetInt32(1)] = reader.GetInt64(2);
            }
        }

        return sites.ToDictionary(static site => site, site => new SiteTrend(visitors[site], halves[site]));
    }

    private static async Task<int> CountHalvesAsync(TenantSession session, DateRange range, string timeZone, CancellationToken cancellationToken)
    {
        await using var command = session.Command(
            $"""
            select (last.at::date - first.at::date) * {HalvesPerDay} + extract(hour from last.at)::integer / {HoursPerHalf} + 1
            from (select $1 at time zone $3 as at) as first, (select ($2 - interval '1 microsecond') at time zone $3 as at) as last
            """);
        command.Parameters.Add(new() { Value = range.From.UtcDateTime });
        command.Parameters.Add(new() { Value = range.Until.UtcDateTime });
        command.Parameters.Add(new() { Value = timeZone });
        return (int)(await command.ExecuteScalarAsync(cancellationToken))!;
    }
}
