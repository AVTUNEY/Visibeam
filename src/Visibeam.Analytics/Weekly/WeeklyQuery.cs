using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Weekly;

public static class WeeklyQuery
{
    public static async Task<IReadOnlyList<WeeklyHour>> RunAsync(TenantSession session, ReportScope scope, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        var local = $"(events.occurred_at at time zone {sql.Zone})";
        await using var command = sql.Command(
            session,
            $"""
            select extract(dow from {local})::integer, extract(hour from {local})::integer, count(distinct events.session_id)
            from events
            where {sql.Matching} and events.kind <> {ReportSql.CustomEvent}
            group by 1, 2
            order by 1, 2
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var hours = new List<WeeklyHour>();
        while (await reader.ReadAsync(cancellationToken))
        {
            hours.Add(new((DayOfWeek)reader.GetInt32(0), reader.GetInt32(1), reader.GetInt64(2)));
        }

        return hours;
    }
}
